using BTLService.Networking;
using BTLService.Utilities;
using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;

namespace BTLService
{
    public partial class StealProcessService
    {
        private StompClient stompClient = new StompClient();
        private readonly ProcessMonitor processMonitor = new ProcessMonitor();
        private readonly TabUrlMonitor tabUrlMonitor = new TabUrlMonitor();
        private System.Timers.Timer timer;

        private readonly SemaphoreSlim _clientLock = new SemaphoreSlim(1, 1);

        private volatile bool _isReconnecting = false;

        public StealProcessService()
        {
            InitializeComponent();
            OnStart();
        }

        protected void OnStart()
        {
            LogHelper.ClearLogFileOnStart();
            _ = ConnectAndSubscribeAsync();

            new Thread(() =>
            {
                try
                {
                    tabUrlMonitor.StartMonitoring("https://example.com");
                }
                catch (Exception Ex)
                {
                    LogHelper.WriteLogError(Ex);
                }
            })
            {
                IsBackground = true
            }.Start();
        }

        private async Task ConnectAndSubscribeAsync()
        {
            if (_isReconnecting) return;
            _isReconnecting = true;

            timer?.Stop();
            LogHelper.WriteLogInfo("Attempting to connect...");

            Uri connectUri = ConfigHelper.GetConnectionUri();   
#if DEBUG
            LogHelper.WriteLogInfo($"DEBUG mode: Connecting to {connectUri}");
#else
            LogHelper.WriteLogInfo($"RELEASE mode: Connecting to {connectUri}");
#endif

            bool isConnected = false;

            while (!isConnected)
            {
                try
                {
                    await _clientLock.WaitAsync();
                    try
                    {
                        stompClient.Dispose();
                        stompClient = new StompClient();

                        await stompClient.ConnectAsync(connectUri);
                        LogHelper.WriteLogInfo("WebSocket connected.");
                        await stompClient.SendConnectFrame(null);
                        LogHelper.WriteLogInfo("STOMP CONNECT frame sent.");

                        await stompClient.SendSubcribeFrame(ConfigHelper.getDestination());
                        LogHelper.WriteLogInfo($"STOMP SUBSRIBED to {ConfigHelper.getDestination()}.");

                        isConnected = true;
                    }
                    finally
                    {
                        _clientLock.Release();
                    }
                }
                catch (Exception Ex)
                {
                    LogHelper.WriteLogError(new Exception($"Connection attempt failed. Retrying in 5s.", Ex));
                    await Task.Delay(5000);
                }
            }

            if (timer == null)
            {
                timer = new System.Timers.Timer(5000);
                timer.Elapsed += async (s, e) => await Running(s, e);
                timer.AutoReset = true;
            }

            timer.Start();
            LogHelper.WriteLogInfo("Service started/reconnected successfully.");
            _isReconnecting = false;
        }

        private async Task Running(object sender, ElapsedEventArgs e)
        {
            if (!await _clientLock.WaitAsync(0))
            {
                LogHelper.WriteLogInfo("Skipping 'Running' tick due to lock contention.");
                return;
            }

            try
            {
                var changes = processMonitor.DetectChanges();
                foreach (var change in changes)
                {
                    change.Process.status = change.NewStatus;
                    string json = JsonHelper.ToJson(change.Process);
                    string sendFrame =
                        "SEND\n" +
                        "destination:/app/process\n" +
                        "content-type:application/json\n" +
                        "\n" +
                        json + '\0';

                    await stompClient.SendStompFrame(sendFrame);
                    //LogHelper.WriteLogInfo(json);
                }
            }
            catch (WebSocketException wsEx)
            {
                LogHelper.WriteLogError(new Exception("Connection lost (WebSocketException). Stopping timer and attempting reconnect.", wsEx));
                _ = ConnectAndSubscribeAsync(); // Kích hoạt kết nối lại (không await)
            }
            catch (ObjectDisposedException odEx)
            {
                LogHelper.WriteLogError(new Exception("Connection lost (ObjectDisposedException). Stopping timer and attempting reconnect.", odEx));
                _ = ConnectAndSubscribeAsync(); // Kích hoạt kết nối lại (không await)
            }
            catch (Exception Ex)
            {
                // Các lỗi logic khác (ví dụ: lỗi JSON, lỗi processMonitor)
                LogHelper.WriteLogError(Ex);
            }
            finally
            {
                _clientLock.Release(); // Luôn trả lại khóa
            }
        }

        protected override void OnStop()
        {
            tabUrlMonitor.StopMonitoring();
            _ = Task.Run(async () =>
            {
                _isReconnecting = true;

                LogHelper.WriteLogInfo("Service stopping...");
                // Chờ hàm Running hết turn 
                await _clientLock.WaitAsync();

                try
                {
                    if (timer != null)
                    {
                        timer.Stop();
                        timer.Dispose();
                        timer = null;
                    }

                    // Đợi gửi disconnect frame xong mới abort socket
                    await stompClient.Disconnect();
                    stompClient.Dispose();

                    LogHelper.WriteLogInfo("Service stopped gracefully.");
                }
                catch (Exception ex)
                {
                    LogHelper.WriteLogError(ex);
                }
                finally
                {
                    // Trả lại "khóa"
                    _clientLock.Release();
                }
            });
        }
    }
}