using System.Windows;
using RecipeBook.Converters;
using RecipeBook.Models;
using RecipeBook.Services;
using Xunit;

namespace RecipeBook.Tests;

public class NotEmptyToVisibilityConverterTests
{
    private readonly NotEmptyToVisibilityConverter _converter = new();

    [Fact]
    public void Convert_NonEmptyString_ReturnsVisible()
    {
        var result = _converter.Convert("Борщ", typeof(Visibility), null, null);
        Assert.Equal(Visibility.Visible, result);
    }

    [Fact]
    public void Convert_EmptyOrNull_ReturnsCollapsed()
    {
        Assert.Equal(Visibility.Collapsed,
            _converter.Convert("", typeof(Visibility), null, null));
        Assert.Equal(Visibility.Collapsed,
            _converter.Convert(null, typeof(Visibility), null, null));
    }
}

public class SessionTests
{
    [Fact]
    public void Session_AdminRole_IsAdminReturnsTrue()
    {
        Session.Set(new User { Login = "admin", Role = new Role { Name = "Администратор" } });
        Assert.True(Session.IsLogged);
        Assert.True(Session.IsAdmin);
        Session.Set(null);
    }

    [Fact]
    public void Session_UserRole_IsAdminReturnsFalse()
    {
        Session.Set(new User { Login = "ivan", Role = new Role { Name = "Пользователь" } });
        Assert.True(Session.IsLogged);
        Assert.False(Session.IsAdmin);
        Session.Set(null);
    }
}