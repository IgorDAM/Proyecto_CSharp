using System.Net;
using FluentAssertions;
using MarinaApi.Exceptions;
using MarinaApi.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace MarinaApi.Tests;

/// <summary>
/// Comprueba, pasando por HTTP de verdad, que los errores del framework
/// (ruta inexistente) y los de dominio (ConflictException) salen con el
/// mismo formato: application/problem+json con traceId.
/// </summary>
public class FormatoErroresTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _cliente;

    public FormatoErroresTests(WebApplicationFactory<Program> factory)
    {
        var servicioMock = new Mock<IBarcoService>();
        servicioMock
            .Setup(s => s.FindByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConflictException("Conflicto de prueba."));

        _cliente = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped(_ => servicioMock.Object);

                // Este test prueba el formato de los errores, no la autenticación:
                // sin FallbackPolicy, las rutas sin atributo no exigen token.
                services.PostConfigure<AuthorizationOptions>(opciones =>
                    opciones.FallbackPolicy = null);
            }))
            .CreateClient();
    }

    [Fact]
    public async Task RutaInexistente_Devuelve404ComoProblemDetails()
    {
        var respuesta = await _cliente.GetAsync("/api/no-existe");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        respuesta.Content.Headers.ContentType!.MediaType
            .Should().Be("application/problem+json");

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        cuerpo.Should().Contain("\"traceId\"");
    }

    [Fact]
    public async Task ConflictException_Devuelve409ComoProblemDetails()
    {
        var respuesta = await _cliente.GetAsync("/api/Barcos/1");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        respuesta.Content.Headers.ContentType!.MediaType
            .Should().Be("application/problem+json");

        var cuerpo = await respuesta.Content.ReadAsStringAsync();
        cuerpo.Should().Contain("\"traceId\"")
            .And.Contain("Conflicto de prueba.");
    }
}