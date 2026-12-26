using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using EvernoteClone.ViewModels;
using Moq;
using Xunit;

namespace EvernoteClone.Tests.ViewModels;

public class LoginVmTests
{
    private readonly Mock<IAuthenticationService> _authentication = new();
    private readonly LoginVm _viewModel;
    private int _authenticatedCount;

    public LoginVmTests()
    {
        _viewModel = new LoginVm(_authentication.Object);
        _viewModel.Authenticated += (_, _) => _authenticatedCount++;
    }

    [Theory]
    [InlineData("", "secret", false)]
    [InlineData(" ", "secret", false)]
    [InlineData("jose@example.com", "", false)]
    [InlineData("jose@example.com", "secret", true)]
    public void LoginCommandRequiresUserNameAndPassword(string userName, string password, bool expected)
    {
        // Arrange: Se parte del formulario vacío.

        // Act: Se rellenan los datos del caso.
        _viewModel.UserName = userName;
        _viewModel.Password = password;

        // Assert: El botón solo se habilita con ambos datos.
        Assert.Equal(expected, _viewModel.LoginCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("other", false)]
    [InlineData("secret", true)]
    public void RegisterCommandRequiresMatchingPasswords(string confirmPassword, bool expected)
    {
        // Arrange: Se rellenan el usuario y la contraseña.
        FillCredentials();

        // Act: Se escribe la confirmación del caso.
        _viewModel.ConfirmPassword = confirmPassword;

        // Assert: Solo se puede registrar si coincide con la contraseña.
        Assert.Equal(expected, _viewModel.RegisterCommand.CanExecute(null));
    }

    [Fact]
    public void PasswordChangeNotifiesCommands()
    {
        // Arrange: Se cuentan los avisos que hacen que los botones se actualicen.
        var loginNotifications = 0;
        var registerNotifications = 0;
        _viewModel.LoginCommand.CanExecuteChanged += (_, _) => loginNotifications++;
        _viewModel.RegisterCommand.CanExecuteChanged += (_, _) => registerNotifications++;

        // Act: Se escribe la contraseña.
        _viewModel.Password = "secret";

        // Assert: Ambos comandos avisan del cambio.
        Assert.Equal(1, loginNotifications);
        Assert.Equal(1, registerNotifications);
    }

    [Fact]
    public async Task LoginCommandWithValidCredentialsRaisesAuthenticated()
    {
        // Arrange: Se rellenan unas credenciales que el servicio acepta.
        FillCredentials();

        // Act: Se inicia sesión.
        await _viewModel.LoginCommand.ExecuteAsync();

        // Assert: Se envían las credenciales, se avisa del acceso y no se registra ninguna cuenta.
        _authentication.Verify(a => a.LoginAsync(
            It.Is<User>(u => u.UserName == "jose@example.com" && u.Password == "secret")), Times.Once);
        _authentication.Verify(a => a.RegisterAsync(It.IsAny<User>()), Times.Never);
        Assert.Equal(1, _authenticatedCount);
        Assert.Null(_viewModel.ErrorMessage);
    }

    [Fact]
    public async Task LoginCommandWithRejectedCredentialsShowsError()
    {
        // Arrange: El servicio rechaza las credenciales.
        FillCredentials();
        _authentication.Setup(a => a.LoginAsync(It.IsAny<User>())).ThrowsAsync(new ServiceException("Rejected"));

        // Act: Se intenta iniciar sesión.
        await _viewModel.LoginCommand.ExecuteAsync();

        // Assert: Se muestra el motivo y no se da acceso.
        Assert.Equal("Rejected", _viewModel.ErrorMessage);
        Assert.Equal(0, _authenticatedCount);
    }

    [Fact]
    public async Task RegisterCommandRegistersInsteadOfLoggingIn()
    {
        // Arrange: Se completa el formulario de registro.
        FillCredentials();
        _viewModel.ConfirmPassword = "secret";
        _viewModel.Name = "Jose";
        _viewModel.LastName = "Luis";

        // Act: Se registra la cuenta.
        await _viewModel.RegisterCommand.ExecuteAsync();

        // Assert: Se crea la cuenta con sus datos y se da acceso sin iniciar sesión aparte.
        _authentication.Verify(a => a.RegisterAsync(
            It.Is<User>(u => u.UserName == "jose@example.com" && u.Name == "Jose" && u.LastName == "Luis")), Times.Once);
        _authentication.Verify(a => a.LoginAsync(It.IsAny<User>()), Times.Never);
        Assert.Equal(1, _authenticatedCount);
    }

    [Fact]
    public async Task SwitchViewCommandTogglesFormAndClearsError()
    {
        // Arrange: Queda en pantalla el error de un intento fallido.
        FillCredentials();
        _authentication.Setup(a => a.LoginAsync(It.IsAny<User>())).ThrowsAsync(new ServiceException("Rejected"));
        await _viewModel.LoginCommand.ExecuteAsync();

        // Act: Se cambia al formulario de registro.
        _viewModel.SwitchViewCommand.Execute(null);

        // Assert: Se muestra el registro sin el error anterior.
        Assert.True(_viewModel.IsRegistering);
        Assert.False(_viewModel.IsLoggingIn);
        Assert.Null(_viewModel.ErrorMessage);
    }

    private void FillCredentials()
    {
        _viewModel.UserName = "jose@example.com";
        _viewModel.Password = "secret";
    }
}
