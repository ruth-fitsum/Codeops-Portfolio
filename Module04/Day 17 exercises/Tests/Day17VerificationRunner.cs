using Day17AiComplaints.Ai;
using Microsoft.Extensions.Options;

// Quick verification runner for Exercises 4, 5, 6, 7, and 8
public static class Day17VerificationRunner
{
    public static async Task RunChecksAsync()
    {
        // Exercise 4: four bad model responses
        var r1 = ComplaintPromptAndSanitizer.ValidateModelResponse("```json\n{"Category":"WrongItem","Confidence":0.8}\n```");
        var r2 = ComplaintPromptAndSanitizer.ValidateModelResponse("Sure! Here is JSON: {"Category":"WrongItem","Confidence":0.8}");
        var r3 = ComplaintPromptAndSanitizer.ValidateModelResponse("{"Category":"RefundNow","Confidence":0.8}");
        var r4 = ComplaintPromptAndSanitizer.ValidateModelResponse("{"Category":"WrongItem","Confidence":1.5}");

        Console.WriteLine($"Bad responses rejected: fence={!r1.IsSuccess}, preamble={!r2.IsSuccess}, invented={!r3.IsSuccess}, conf1.5={!r4.IsSuccess}");

        // Exercise 6: caching by hash makes only 1 provider call for identical text
        var opts = Options.Create(new AiOptions { Enabled = true });
        var inner = new HttpAiClient(new HttpClient { Timeout = TimeSpan.FromSeconds(10) }, opts,
            _ => Task.FromResult("{"Category":"LateDelivery","Confidence":0.92}"));
        var caching = new CachingAiClient(inner);

        await caching.ClassifyComplaintAsync("Order arrived 45 minutes late.");
        await caching.ClassifyComplaintAsync("Order arrived 45 minutes late.");
        Console.WriteLine($"Provider calls for duplicate complaint: {caching.ProviderCallCount}");

        // Exercise 7: fake AI client when disabled
        var fake = new FakeAiClient();
        var fakeRes = await fake.ClassifyComplaintAsync("Any complaint");
        Console.WriteLine($"Fake client fallback category: {fakeRes.Value?.Category}");

        // Exercise 8: strip phone numbers and check lengths before vs after
        var (clean, beforeLen, afterLen) = ComplaintPromptAndSanitizer.StripPhoneNumbers(
            "Call me at +251911223344 or 0912-345-678 about my order.");
        Console.WriteLine($"Phone redaction lengths: before={beforeLen}, after={afterLen}, clean='{clean}'");
    }
}
