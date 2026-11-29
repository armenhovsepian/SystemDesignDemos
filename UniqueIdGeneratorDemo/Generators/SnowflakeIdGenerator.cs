
namespace UniqueIdGeneratorDemo.Generators
{
    public class SnowflakeIdGenerator
    {
        // Default custom epoch: 2024-01-01T00:00:00Z in Unix milliseconds
        public const long DefaultEpochMs = 1704067200000L;

        private const int NodeIdBits = 10;
        private const int SequenceBits = 12;

        private const long MaxNodeId = (1L << NodeIdBits) - 1;       // 1023
        private const long MaxSequence = (1L << SequenceBits) - 1;   // 4095

        private const int NodeIdShift = SequenceBits;                          // 12
        private const int TimestampShift = NodeIdBits + SequenceBits;          // 22

        private readonly long _epochMs;
        private readonly long _nodeId;
        private readonly Lock _lock = new();

        private long _lastTimestampMs = -1L;
        private long _sequence = 0L;

        public SnowflakeIdGenerator(long nodeId, long epochMs = DefaultEpochMs)
        {
            if (nodeId < 0 || nodeId > MaxNodeId)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(nodeId),
                    $"Node ID must be between 0 and {MaxNodeId}.");
            }

            _nodeId = nodeId;
            _epochMs = epochMs;
        }

        public long NextId()
        {
            lock (_lock)
            {
                long timestamp = CurrentTimestampMs();

                // Handle backward clock jumps (e.g., NTP adjustment)
                if (timestamp < _lastTimestampMs)
                {
                    long offset = _lastTimestampMs - timestamp;
                    throw new InvalidOperationException(
                        $"System clock moved backward by {offset} ms. Refusing to generate ID.");
                }

                if (timestamp == _lastTimestampMs)
                {
                    _sequence = (_sequence + 1) & MaxSequence;
                    if (_sequence == 0)
                    {
                        // Sequence exhausted for this millisecond; spin until next ms
                        timestamp = WaitNextMillisecond(_lastTimestampMs);
                    }
                }
                else
                {
                    _sequence = 0L;
                }

                _lastTimestampMs = timestamp;

                return ((timestamp - _epochMs) << TimestampShift)
                     | (_nodeId << NodeIdShift)
                     | _sequence;
            }
        }

        public (DateTimeOffset TimestampUtc, long NodeId, long Sequence) Decode(long id)
        {
            long sequence = id & MaxSequence;
            long nodeId = (id >> NodeIdShift) & MaxNodeId;
            long timestampMs = (id >> TimestampShift) + _epochMs;

            return (DateTimeOffset.FromUnixTimeMilliseconds(timestampMs), nodeId, sequence);
        }

        private static long CurrentTimestampMs() =>
        DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        private static long WaitNextMillisecond(long lastTimestamp)
        {
            long timestamp = CurrentTimestampMs();
            while (timestamp <= lastTimestamp)
            {
                Thread.SpinWait(32);
                timestamp = CurrentTimestampMs();
            }
            return timestamp;
        }
    }

}
