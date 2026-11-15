using Pricing.Application;
using Pricing.Application.Models;

namespace Pricing.Tests;

public static class TestRequests
{
    public static TenantContext StudioA()
    {
        return new TenantContext("studio-a");
    }

    public static TenantContext StudioB()
    {
        return new TenantContext("studio-b");
    }

    // S1: client-a-01, DEV 490 min, CONS 120 min.
    public static QuoteRequest S1()
    {
        QuoteRequest request = Request("client-a-01", "DEV", 490);
        request.Lines.Add(new QuoteLineRequest { ServiceCode = "CONS", Minutes = 120 });
        return request;
    }

    // S2: client-a-02 (lojalus), kuponas WELCOME15, DEV 1200 min.
    public static QuoteRequest S2()
    {
        QuoteRequest request = Request("client-a-02", "DEV", 1200);
        request.PromoCode = "WELCOME15";
        return request;
    }

    // S3: SPRING10 galiojo iki 2026-12-31, sąskaitos data 2027-01-10.
    public static QuoteRequest S3()
    {
        QuoteRequest request = Request("client-a-01", "DEV", 60);
        request.InvoiceDate = new DateOnly(2027, 1, 10);
        request.PromoCode = "SPRING10";
        return request;
    }

    // Viena eilutė, data 2026-11-10, be kupono.
    public static QuoteRequest Request(string clientId, string serviceCode, int minutes)
    {
        QuoteRequest request = new QuoteRequest();
        request.ClientId = clientId;
        request.InvoiceDate = new DateOnly(2026, 11, 10);
        request.Lines.Add(new QuoteLineRequest { ServiceCode = serviceCode, Minutes = minutes });
        return request;
    }
}
