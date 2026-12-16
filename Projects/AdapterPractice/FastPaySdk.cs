// Modern vendor: request/response objects, amounts in minor units (long)
public class FastPayRequest
{
    public string Token { get; set; } = "";
    public long AmountMinor { get; set; }
    public string Currency { get; set; } = "INR";
}

public class FastPayResponse
{
    public string Status { get; set; } = "";     // "succeeded" or "failed"
    public string Id { get; set; } = "";
    public string? Error { get; set; }
}
public class FastPaySdk
{
    public FastPayResponse CreateCharge(FastPayRequest request) =>
    request.AmountMinor > 0 
    ? new FastPayResponse{Status = "succeeded",  Id = $"FP-{request.AmountMinor}" }
    : new FastPayResponse { Status = "failed", Error = "Invalid amount" };
}