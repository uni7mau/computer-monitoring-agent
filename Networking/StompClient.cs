using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BTLService.Networking
{
    // Change if use other connection format
    internal class StompClient : IDisposable
    {
        private ClientWebSocket ws = new ClientWebSocket();

        public async Task ConnectAsync(Uri uri)
        {
            await ws.ConnectAsync(uri, CancellationToken.None);
        }

        public async Task SendStompFrame(string frame)
        {
            if (ws != null && ws.State == WebSocketState.Open)
            {
                var buffer = Encoding.UTF8.GetBytes(frame);
                await ws.SendAsync(
                    new ArraySegment<byte>(buffer),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None);
            }
        }

        public async Task SendConnectFrame(string token = null)
        {
            var frame = new StringBuilder();
            frame.AppendLine("CONNECT");
            frame.AppendLine("accept-version:1.2");
            frame.AppendLine("host:localhost");
            if (!String.IsNullOrEmpty(token)) frame.AppendLine($"Authorization: Bearer {token}");
            // Handle if does not have any token
            frame.AppendLine();
            frame.Append("\0");

            await SendStompFrame(frame.ToString());
        }

        public async Task SendSubcribeFrame(string destination)
        {
            var frame = new StringBuilder();
            frame.AppendLine("SUBSCRIBE");
            frame.AppendLine("id:sub-0");
            frame.AppendLine("host:localhost");
            frame.AppendLine($"destination:{destination}");
            frame.AppendLine();
            frame.Append("\0");

            await SendStompFrame(frame.ToString());
        }

        public async Task Disconnect()
        {
            if (ws != null && ws.State == WebSocketState.Open)
            {
                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
            }
        }

        public void Dispose()
        {
            if (ws != null)
            {
                if (ws.State == WebSocketState.Open || ws.State == WebSocketState.CloseReceived)
                {
                    // ép đóng nếu chưa gọi DisconnectAsync
                    ws.Abort();
                }

                ws.Dispose();
                ws = null;
            }
        }
    }
}
