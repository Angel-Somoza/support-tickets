using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Services;

namespace Tickets.Tests;

public class AuthServiceTests
{
    private readonly FakeUserAuthRepository _repository = new();
    private readonly FakePasswordVerifier _verifier = new();
    private readonly FakeTokenService _tokens = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _repository.Add(TestUsers.Admin());
        _service = new AuthService(
            _repository, _verifier, _tokens, new AuthOptions(), NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task Login_ReturnsSuccessAndToken_WithValidCredentials()
    {
        var result = await _service.LoginAsync("A1", TestUsers.Password, CancellationToken.None);

        Assert.Equal(LoginOutcome.Success, result.Outcome);
        Assert.NotNull(result.Success);
        Assert.Equal("fake-token-A1", result.Success!.Token);
        Assert.Equal("Administrador Demo", result.Success.FullName);
    }

    [Fact]
    public async Task Login_NormalizesCode_WithSpacesAndLowercase()
    {
        var result = await _service.LoginAsync("  a1 ", TestUsers.Password, CancellationToken.None);

        Assert.Equal(LoginOutcome.Success, result.Outcome);
    }

    [Theory]
    [InlineData("", "Clave#Segura1")]
    [InlineData(null, "Clave#Segura1")]
    [InlineData("X1", "Clave#Segura1")]
    [InlineData("A0", "Clave#Segura1")]
    [InlineData("U012", "Clave#Segura1")]
    [InlineData("A1; DROP TABLE users", "Clave#Segura1")]
    [InlineData("A1", "")]
    [InlineData("A1", null)]
    public async Task Login_ReturnsInvalidInput_WhenFormatIsWrong(string? code, string? password)
    {
        var result = await _service.LoginAsync(code, password, CancellationToken.None);

        Assert.Equal(LoginOutcome.InvalidInput, result.Outcome);
        Assert.True(_tokens.CreateCalls == 0, "No debe generarse un token con datos invalidos");
    }

    [Fact]
    public async Task Login_ReturnsInvalidInput_WhenPasswordIsTooLong()
    {
        var result = await _service.LoginAsync("A1", new string('x', 129), CancellationToken.None);

        Assert.Equal(LoginOutcome.InvalidInput, result.Outcome);
    }

    [Fact]
    public async Task Login_ReturnsInvalidCredentials_WhenUserDoesNotExist()
    {
        var result = await _service.LoginAsync("A99", TestUsers.Password, CancellationToken.None);

        Assert.Equal(LoginOutcome.InvalidCredentials, result.Outcome);
        Assert.True(_verifier.VerifyCalls == 1, "Debe hacer la verificacion igual para no revelar si el usuario existe");
    }

    [Fact]
    public async Task Login_RegistersFailedAttempt_WhenPasswordIsWrong()
    {
        var result = await _service.LoginAsync("A1", "otra-clave", CancellationToken.None);

        Assert.Equal(LoginOutcome.InvalidCredentials, result.Outcome);
        Assert.Equal(1, _repository.RegisterFailedCalls);
        Assert.Equal(0, _tokens.CreateCalls);
    }

    [Fact]
    public async Task Login_LocksAccount_OnFifthFailedAttempt()
    {
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var failure = await _service.LoginAsync("A1", "otra-clave", CancellationToken.None);
            Assert.Equal(LoginOutcome.InvalidCredentials, failure.Outcome);
        }

        var fifth = await _service.LoginAsync("A1", "otra-clave", CancellationToken.None);

        Assert.Equal(LoginOutcome.Locked, fifth.Outcome);
    }

    [Fact]
    public async Task Login_ReturnsLocked_WhenAccountIsLocked_EvenWithCorrectPassword()
    {
        _repository.Add(TestUsers.Admin(isLocked: true));

        var result = await _service.LoginAsync("A1", TestUsers.Password, CancellationToken.None);

        Assert.Equal(LoginOutcome.Locked, result.Outcome);
        Assert.Equal(0, _tokens.CreateCalls);
        Assert.Equal(0, _verifier.VerifyCalls);
    }

    [Fact]
    public async Task Login_ReturnsInvalidCredentials_WhenUserIsInactive_WithoutCountingAttempt()
    {
        _repository.Add(TestUsers.Admin(isActive: false));

        var result = await _service.LoginAsync("A1", TestUsers.Password, CancellationToken.None);

        Assert.Equal(LoginOutcome.InvalidCredentials, result.Outcome);
        Assert.Equal(0, _repository.RegisterFailedCalls);
        Assert.Equal(0, _tokens.CreateCalls);
    }

    [Fact]
    public async Task Login_ResetsFailedAttempts_OnSuccess()
    {
        await _service.LoginAsync("A1", "otra-clave", CancellationToken.None);
        await _service.LoginAsync("A1", "otra-clave", CancellationToken.None);

        var result = await _service.LoginAsync("A1", TestUsers.Password, CancellationToken.None);

        Assert.Equal(LoginOutcome.Success, result.Outcome);
        Assert.Equal(1, _repository.ResetCalls);
        Assert.Equal(0, _repository.FailedAttempts);
    }
}