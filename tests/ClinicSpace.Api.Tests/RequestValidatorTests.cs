using ClinicSpace.Api.Validation;

namespace ClinicSpace.Api.Tests;

public class RequestValidatorTests : IDisposable
{
    private readonly TestDatabase _t = new();
    private static readonly DateTime UkNow = TestDatabase.Now.UtcDateTime;

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var errors = RequestValidator.Validate(_t.ValidRequest(), UkNow);
        Assert.Empty(errors);
    }

    [Fact]
    public void End_before_start_is_rejected()
    {
        var dto = _t.ValidRequest() with { EndDateTime = new DateTime(2026, 12, 10, 8, 0, 0) };
        var errors = RequestValidator.Validate(dto, UkNow);
        Assert.Contains("endDateTime", errors.Keys);
    }

    [Fact]
    public void Start_in_the_past_is_rejected()
    {
        var dto = _t.ValidRequest() with { StartDateTime = new DateTime(2026, 11, 30, 9, 0, 0) };
        var errors = RequestValidator.Validate(dto, UkNow);
        Assert.Contains("startDateTime", errors.Keys);
    }

    [Fact]
    public void Terms_must_be_accepted()
    {
        var dto = _t.ValidRequest() with { TermsAccepted = false };
        var errors = RequestValidator.Validate(dto, UkNow);
        Assert.Contains("termsAccepted", errors.Keys);
    }

    [Fact]
    public void Sink_and_couch_must_be_explicitly_chosen()
    {
        var dto = _t.ValidRequest() with { SinkRequired = null, ClinicalCouchRequired = null };
        var errors = RequestValidator.Validate(dto, UkNow);
        Assert.Contains("sinkRequired", errors.Keys);
        Assert.Contains("clinicalCouchRequired", errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("jo@nodomain")]
    [InlineData("Jo Smith <jo@example.nhs.uk>")]
    public void Invalid_budget_holder_email_is_rejected(string email)
    {
        var dto = _t.ValidRequest() with { BudgetHolderEmail = email };
        var errors = RequestValidator.Validate(dto, UkNow);
        Assert.Contains("budgetHolderEmail", errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("CC 1234")]
    [InlineData("CC;DROP")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")] // 21 characters
    public void Invalid_cost_code_is_rejected(string costCode)
    {
        var dto = _t.ValidRequest() with { CostCode = costCode };
        var errors = RequestValidator.Validate(dto, UkNow);
        Assert.Contains("costCode", errors.Keys);
    }

    public void Dispose() => _t.Dispose();
}
