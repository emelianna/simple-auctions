using Microsoft.AspNetCore.Http;
using NSubstitute;
using SimpleAuctions.Endpoints;
using Xunit;

namespace SimpleAuctions.Tests.UnitTests.Endpoints;

public class LogoutTest
{
    [Fact] //TM-AUTH-19
    public void Logout_ReturnsNoContent_ClearSessionAndDeleteCookieTest()
    {
        //Given
        var context = new DefaultHttpContext();
        var session = Substitute.For<ISession>();
        context.Session = session;
        //When
        IResult result = AuthEndpoints.Logout(context);
        //Then
        var statusResult = Assert.IsAssignableFrom<IStatusCodeHttpResult>(result);
        Assert.Equal(StatusCodes.Status204NoContent, statusResult.StatusCode);

        session.Received(1).Clear();

        string setCookie = context.Response.Headers.SetCookie.ToString();
        Assert.Contains("SimpleAuctions.Session=", setCookie);
        Assert.Contains("expires=Thu, 01 Jan 1970", setCookie);
    }
}