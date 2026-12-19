using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace TestRealLibrarbyPoject1;

[TestClass]
public class PasswordResetTests
{
    private const string LinkBase = "https://example.test";
    private const string Email = "user@example.com";

    private readonly FakePasswordResetStore _store = new();
    private readonly FakeEmailSender _email = new();
    private readonly PasswordResetService _service;

    public PasswordResetTests()
    {
        _service = new PasswordResetService(_store, _email);
        _store.Accounts.Add(Email);
    }

    // ---- Requesting a reset link ----

    [TestMethod]
    public async Task Request_ExistingEmail_SendsEmailWithResetLink()
    {
        var result = await _service.RequestResetAsync(new ForgotPasswordInput { Email = Email }, LinkBase);

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("reset_link_sent", result.Code);
        Assert.AreEqual(1, _email.Sent.Count);
        Assert.AreEqual(Email, _email.Sent[0].To);
        StringAssert.Contains(_email.Sent[0].Body, "https://example.test/reset-password?email=user%40example.com&token=token-123");
    }

    [TestMethod]
    public async Task Request_UnknownEmail_GivesSameAnswerAndSendsNothing()
    {
        var known = await _service.RequestResetAsync(new ForgotPasswordInput { Email = Email }, LinkBase);
        _email.Sent.Clear();

        var unknown = await _service.RequestResetAsync(new ForgotPasswordInput { Email = "nobody@example.com" }, LinkBase);

        Assert.AreEqual(known.Status, unknown.Status);
        Assert.AreEqual(known.Code, unknown.Code);
        Assert.AreEqual(known.Message, unknown.Message);
        Assert.AreEqual(0, _email.Sent.Count);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("abc")]
    [DataRow("a@b")]
    [DataRow("a b@c.com")]
    [DataRow("user@@example.com")]
    public async Task Request_InvalidEmail_IsRejectedAndSendsNothing(string email)
    {
        var result = await _service.RequestResetAsync(new ForgotPasswordInput { Email = email }, LinkBase);

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("validation_failed", result.Code);
        Assert.IsTrue(result.Errors!.ContainsKey("email"));
        Assert.AreEqual(0, _email.Sent.Count);
    }

    [TestMethod]
    public async Task Request_MissingEmail_IsRejected()
    {
        var result = await _service.RequestResetAsync(new ForgotPasswordInput { Email = null }, LinkBase);

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("email"));
    }

    [TestMethod]
    public async Task Request_EmailWithSpaces_IsTrimmed()
    {
        await _service.RequestResetAsync(new ForgotPasswordInput { Email = "  user@example.com  " }, LinkBase);

        Assert.AreEqual(1, _email.Sent.Count);
        Assert.AreEqual(Email, _email.Sent[0].To);
    }

    [TestMethod]
    public async Task Request_TokenIsUrlEncodedInLink()
    {
        _store.TokenToIssue = "a+b/c=";

        await _service.RequestResetAsync(new ForgotPasswordInput { Email = Email }, LinkBase);

        StringAssert.Contains(_email.Sent[0].Body, "token=a%2Bb%2Fc%3D");
    }

    // ---- Resetting the password ----

    [TestMethod]
    public async Task Reset_ValidToken_ChangesPassword()
    {
        var result = await _service.ResetAsync(
            new ResetPasswordInput { Email = Email, Token = "token-123", NewPassword = "NewPass123!" });

        Assert.AreEqual(ResultStatus.Ok, result.Status);
        Assert.AreEqual("password_reset", result.Code);
        Assert.AreEqual(1, _store.Resets.Count);
        Assert.AreEqual("NewPass123!", _store.Resets[0].Password);
    }

    [TestMethod]
    public async Task Reset_WrongToken_IsRejected()
    {
        var result = await _service.ResetAsync(
            new ResetPasswordInput { Email = Email, Token = "wrong", NewPassword = "NewPass123!" });

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("invalid_token", result.Code);
        Assert.AreEqual(0, _store.Resets.Count);
    }

    [TestMethod]
    public async Task Reset_UnknownEmail_GivesTheSameAnswerAsAWrongToken()
    {
        var result = await _service.ResetAsync(
            new ResetPasswordInput { Email = "nobody@example.com", Token = "token-123", NewPassword = "NewPass123!" });

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("invalid_token", result.Code);
    }

    [TestMethod]
    public async Task Reset_SameLinkTwice_SecondTimeIsRejected()
    {
        var input = new ResetPasswordInput { Email = Email, Token = "token-123", NewPassword = "NewPass123!" };

        var first = await _service.ResetAsync(input);
        var second = await _service.ResetAsync(input);

        Assert.AreEqual(ResultStatus.Ok, first.Status);
        Assert.AreEqual(ResultStatus.Invalid, second.Status);
        Assert.AreEqual("invalid_token", second.Code);
    }

    [TestMethod]
    public async Task Reset_WeakPassword_IsRejectedWithTheReason()
    {
        _store.RejectPasswordWith = "Passwords must have at least one digit.";

        var result = await _service.ResetAsync(
            new ResetPasswordInput { Email = Email, Token = "token-123", NewPassword = "weak" });

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("password_rejected", result.Code);
        Assert.AreEqual("Passwords must have at least one digit.", result.Errors!["newPassword"]);
    }

    [TestMethod]
    public async Task Reset_MissingFields_ReportsEachOne()
    {
        var result = await _service.ResetAsync(new ResetPasswordInput());

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.AreEqual("validation_failed", result.Code);
        Assert.IsTrue(result.Errors!.ContainsKey("email"));
        Assert.IsTrue(result.Errors.ContainsKey("token"));
        Assert.IsTrue(result.Errors.ContainsKey("newPassword"));
        Assert.AreEqual(0, _store.Resets.Count);
    }

    [TestMethod]
    public async Task Reset_InvalidEmail_IsRejected()
    {
        var result = await _service.ResetAsync(
            new ResetPasswordInput { Email = "abc", Token = "token-123", NewPassword = "NewPass123!" });

        Assert.AreEqual(ResultStatus.Invalid, result.Status);
        Assert.IsTrue(result.Errors!.ContainsKey("email"));
    }
}