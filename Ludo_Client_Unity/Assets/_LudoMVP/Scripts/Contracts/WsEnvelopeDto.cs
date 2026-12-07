#nullable enable
#nullable enable
namespace Ludo.Contracts
{
    public class WsEnvelopeDto
    {
        public string EventType { get; set; } = string.Empty;
        public long Timestamp { get; set; }
        public object? Data { get; set; }

        public static WsEnvelopeDto<T> Create<T>(string eventType, T data)
        {
            return new WsEnvelopeDto<T>
            {
                EventType = eventType,
                Timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Data = data
            };
        }
    }

    public class WsEnvelopeDto<T>
    {
        public string EventType { get; set; } = string.Empty;
        public long Timestamp { get; set; }
        public T? Data { get; set; }
    }
}

