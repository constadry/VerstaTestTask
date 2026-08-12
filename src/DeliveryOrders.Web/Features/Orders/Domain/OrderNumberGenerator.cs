using System.Security.Cryptography;

namespace DeliveryOrders.Web.Features.Orders.Domain;

public static class OrderNumberGenerator
{
    private const string OrderNumberPrefix = "ORD";
    private const int RandomSuffixByteCount = 4;

    public static string New(DateTimeOffset now)
    {
        Span<byte> randomBytes = stackalloc byte[RandomSuffixByteCount];
        RandomNumberGenerator.Fill(randomBytes);
        var randomPart = Convert.ToHexString(randomBytes);

        return $"{OrderNumberPrefix}-{now:yyyyMMddHHmmssfff}-{randomPart}";
    }
}
