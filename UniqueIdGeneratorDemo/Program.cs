using UniqueIdGeneratorDemo.Generators;

namespace UniqueIdGeneratorDemo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            TestSnowflakeIdGenerator();

            TestDateHashOrderNumberGenerator();
        }


        static void TestSnowflakeIdGenerator()
        {
            var generator = new SnowflakeIdGenerator(nodeId: 1);
            for (int i = 0; i < 10; i++)
            {
                long id = generator.NextId();
                var parts = generator.Decode(id);

                Console.WriteLine($"ID:        {id}");
                Console.WriteLine($"Timestamp: {parts.TimestampUtc:O}");
                Console.WriteLine($"Node ID:   {parts.NodeId}");
                Console.WriteLine($"Sequence:  {parts.Sequence}");
            }
        }

        static void TestDateHashOrderNumberGenerator()
        {
            var generator = new DateHashOrderNumberGenerator();
            Console.WriteLine("CartNumber: " + generator.GenerateCartNumber());
            Console.WriteLine("OrderNumber: " + generator.GenerateOrderNumber());
        }
    }
}
