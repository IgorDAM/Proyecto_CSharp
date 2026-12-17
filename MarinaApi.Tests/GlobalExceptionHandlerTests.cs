using FluentAssertions;
using MarinaApi.Exceptions;
using MarinaApi.Handlers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace MarinaApi.Tests;

public class GlobalExceptionHandlerTests
{
    private readonly Mock<IProblemDetailsService> _problemDetailsMock = new();
    private readonly GlobalExceptionHandler _handler;

    public GlobalExceptionHandlerTests()
    {
        _problemDetailsMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .ReturnsAsync(true);

        _handler = new GlobalExceptionHandler(
            _problemDetailsMock.Object,
            NullLogger<GlobalExceptionHandler>.Instance);
    }

    [Fact]
    public async Task TryHandleAsync_CuandoNotFound_Devuelve404()
    {
        // Arrange
        var contexto = new DefaultHttpContext();
        var excepcion = new NotFoundException("Barco", 9999);

        // Act
        var gestionada = await _handler.TryHandleAsync(
            contexto, excepcion, CancellationToken.None);

        // Assert
        gestionada.Should().BeTrue();
        contexto.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Fact]
    public async Task TryHandleAsync_CuandoConflict_Devuelve409()
    {
        // Arrange
        var contexto = new DefaultHttpContext();
        var conflictExcepcion = new ConflictException("Este barco ya existe en el puerto.");

        // Act
        var gestionada = await _handler.TryHandleAsync(
            contexto, conflictExcepcion, CancellationToken.None);

        // Assert
        gestionada.Should().BeTrue();
        contexto.Response.StatusCode.Should().Be(StatusCodes.Status409Conflict);
    }

    [Fact]
    public async Task TryHandleAsync_CuandoErrorInesperado_Devuelve500SinDetalleInterno()
    {
        // Arrange
        var contexto = new DefaultHttpContext();
        var excepcion = new InvalidOperationException("Password=secreta");

        ProblemDetailsContext? capturado = null;
        _problemDetailsMock
            .Setup(p => p.TryWriteAsync(It.IsAny<ProblemDetailsContext>()))
            .Callback<ProblemDetailsContext>(c => capturado = c)
            .ReturnsAsync(true);

        // Act
        await _handler.TryHandleAsync(contexto, excepcion, CancellationToken.None);

        // Assert
        contexto.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        capturado!.ProblemDetails.Detail.Should().Be("Ha ocurrido un error inesperado.");
        
    }
}