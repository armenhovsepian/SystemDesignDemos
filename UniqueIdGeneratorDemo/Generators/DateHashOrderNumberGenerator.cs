using System.Security.Cryptography;
using System.Text;

namespace UniqueIdGeneratorDemo.Generators
{
    public class DateHashOrderNumberGenerator
    {
        private static readonly DateTime _baseDate = new DateTime(2020, 1, 1);
        private static readonly char[] _chars = "BCDFGHJKLMNPQRSTVWXYZ3456789".ToCharArray();
        private static readonly string _cartNumberTemplate = "CART-{0}";
        private static readonly string _orderNumberTemplate = "ORDER-{0}";

        public string GenerateCartNumber()
        {
            DateTime utcNow = DateTime.UtcNow;
            double totalDays = (utcNow - _baseDate).TotalDays;
            int num = utcNow.Second + utcNow.Minute * 60 + utcNow.Hour * 60 * 60;
            string str = $"{totalDays.ToString("00000")}-{num.ToString("000000")}-{GenerateRandomString(_chars, 5)}";
            return string.Format(_cartNumberTemplate ?? "{0}", (object)str);
        }

        public string GenerateOrderNumber()
        {
            DateTime utcNow = DateTime.UtcNow;
            double totalDays = (utcNow - _baseDate).TotalDays;
            int num = utcNow.Second + utcNow.Minute * 60 + utcNow.Hour * 60 * 60;
            string str = $"{totalDays.ToString("00000")}-{num.ToString("00000")}-{GenerateRandomString(_chars, 5)}";
            return string.Format(_orderNumberTemplate ?? "{0}", (object)str);
        }

        private static string GenerateRandomString(char[] chars, int size)
        {
            byte[] data = new byte[4 * size];
            using (RNGCryptoServiceProvider cryptoServiceProvider = new RNGCryptoServiceProvider())
                cryptoServiceProvider.GetBytes(data);
            StringBuilder stringBuilder = new StringBuilder(size);
            for (int index1 = 0; index1 < size; ++index1)
            {
                long index2 = (long)BitConverter.ToUInt32(data, index1 * 4) % (long)chars.Length;
                stringBuilder.Append(chars[index2]);
            }
            return stringBuilder.ToString();
        }
    }
}
