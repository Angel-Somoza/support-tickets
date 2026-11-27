using Microsoft.Extensions.Logging.Abstractions;
using Tickets.Business.Models;
using Tickets.Business.Security;
using Tickets.Business.Services;
using Tickets.DataAccess.Entities;
using Tickets.DataAccess.Repositories;

namespace Tickets.Tests;

public class UserServiceTests
{
    private const string ValidPassword = "Clave#Segura2026";
    private const int ActorId = 1;

    private readonly FakeUserRepository _repository = new();
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new UserService(_repository, new FakePasswordHasher(), NullLogger<UserService>.Instance);
    }

    private static CreateUserCommand ValidCommand(
        string? role = "Requester",
        string? email = "Nuevo.Usuario@Gmail.com",
        string? password = ValidPassword,
        string? specialty = null,
        string? fullName = "Nuevo Usuario",
        string? area = "Ventas") =>
        new(fullName, email, area, role, password, specialty);

    [Fact]
    public async Task Create_ReturnsCreated_AndPassesHashedPasswordAndActor()
    {
        var result = await _service.CreateAsync(ValidCommand(), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.Created, result.Outcome);
        Assert.NotNull(_repository.LastUser);
        Assert.Equal("hash:" + ValidPassword, _repository.LastUser!.PasswordHash);
        Assert.NotEqual(ValidPassword, _repository.LastUser.PasswordHash);
        Assert.Equal(ActorId, _repository.LastActorId);
        Assert.Equal(UserRole.Requester, _repository.LastUser.Role);
    }

    [Fact]
    public async Task Create_NormalizesEmailToLowercase_AndTrimsText()
    {
        await _service.CreateAsync(
            ValidCommand(email: "  Nuevo.Usuario@Gmail.com ", fullName: "  Nuevo Usuario  "), ActorId, CancellationToken.None);

        Assert.Equal("nuevo.usuario@gmail.com", _repository.LastUser!.Email);
        Assert.Equal("Nuevo Usuario", _repository.LastUser.FullName);
    }

    [Theory]
    [InlineData("Administrator", UserRole.Administrator)]
    [InlineData("technician", UserRole.Technician)]
    [InlineData(" Requester ", UserRole.Requester)]
    public async Task Create_AcceptsRoleNames_IgnoringCase(string role, UserRole expected)
    {
        var result = await _service.CreateAsync(
            ValidCommand(role: role, specialty: "Redes"), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.Created, result.Outcome);
        Assert.Equal(expected, _repository.LastUser!.Role);
    }

    [Theory]
    [InlineData("Boss")]
    [InlineData("1")]
    [InlineData("0")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Create_RejectsInvalidRole(string? role)
    {
        var result = await _service.CreateAsync(ValidCommand(role: role), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Fact]
    public async Task Create_Technician_RequiresSpecialty()
    {
        var result = await _service.CreateAsync(
            ValidCommand(role: "Technician", specialty: null), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
        Assert.True(result.Errors!.Any(e => e.Contains("especialidad")), "Debe indicar que falta la especialidad");
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Fact]
    public async Task Create_Technician_PassesSpecialty()
    {
        var result = await _service.CreateAsync(
            ValidCommand(role: "Technician", specialty: " Redes "), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.Created, result.Outcome);
        Assert.Equal("Redes", _repository.LastUser!.Specialty);
    }

    [Fact]
    public async Task Create_IgnoresSpecialty_ForNonTechnicians()
    {
        await _service.CreateAsync(
            ValidCommand(role: "Requester", specialty: "Redes"), ActorId, CancellationToken.None);

        Assert.Null(_repository.LastUser!.Specialty);
    }

    [Theory]
    [InlineData("Corta#1Aa")]
    [InlineData("sinmayusculas#2026")]
    [InlineData("SINMINUSCULAS#2026")]
    [InlineData("SinNumeros#Abcdef")]
    [InlineData("SinSimbolo2026Abc")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Create_RejectsWeakPasswords(string? password)
    {
        var result = await _service.CreateAsync(ValidCommand(password: password), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Fact]
    public async Task Create_RejectsPasswordLongerThanMaximum()
    {
        var tooLong = "Aa1#" + new string('x', 130);

        var result = await _service.CreateAsync(ValidCommand(password: tooLong), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sin-arroba")]
    [InlineData("a@b")]
    [InlineData("a b@c.com")]
    [InlineData(null)]
    public async Task Create_RejectsInvalidEmail(string? email)
    {
        var result = await _service.CreateAsync(ValidCommand(email: email), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
        Assert.Equal(0, _repository.CreateCalls);
    }

    [Theory]
    [InlineData("ab", "Ventas")]
    [InlineData("Nombre Valido", "x")]
    [InlineData("", "Ventas")]
    [InlineData(null, null)]
    public async Task Create_RejectsShortNameOrArea(string? fullName, string? area)
    {
        var result = await _service.CreateAsync(
            ValidCommand(fullName: fullName, area: area), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
    }

    [Fact]
    public async Task Create_ReportsAllValidationErrorsAtOnce()
    {
        var result = await _service.CreateAsync(
            new CreateUserCommand("", "malo", "", "Boss", "123", null), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.InvalidInput, result.Outcome);
        Assert.True(result.Errors!.Count >= 5, "Debe devolver todos los errores juntos para mostrarlos por campo");
    }

    [Fact]
    public async Task Create_ReturnsEmailTaken_WhenRepositoryReportsDuplicate()
    {
        _repository.ThrowDuplicateEmail = true;

        var result = await _service.CreateAsync(ValidCommand(), ActorId, CancellationToken.None);

        Assert.Equal(CreateUserOutcome.EmailTaken, result.Outcome);
        Assert.Null(result.User);
    }

    [Fact]
    public void PasswordPolicy_AcceptsDemoPasswords()
    {
        Assert.Empty(PasswordPolicy.Validate("Admin#Demo2026"));
        Assert.Empty(PasswordPolicy.Validate("Solicitante#Demo2026"));
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public NewUser? LastUser { get; private set; }

        public int? LastActorId { get; private set; }

        public int CreateCalls { get; private set; }

        public bool ThrowDuplicateEmail { get; set; }

        public Task<CreatedUser> CreateAsync(NewUser user, int actorUserId, CancellationToken cancellationToken)
        {
            CreateCalls++;
            if (ThrowDuplicateEmail)
            {
                throw new EmailAlreadyExistsException();
            }

            LastUser = user;
            LastActorId = actorUserId;
            return Task.FromResult(new CreatedUser(
                10, "U10", user.FullName, user.Email, user.Area, user.Role, user.Specialty));
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;
    }
}