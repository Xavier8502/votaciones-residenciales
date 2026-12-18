
using NSubstitute;
using VotacionesResidenciales.Application.Common.Exceptions;
using VotacionesResidenciales.Application.Features.Inmuebles.Commands.ActualizarInmueble;
using VotacionesResidenciales.Domain.Entities;
using VotacionesResidenciales.Domain.Enums;
using VotacionesResidenciales.Domain.Interfaces;
using VotacionesResidenciales.Domain.Interfaces.Repositories;

namespace VotacionesResidenciales.Application.Tests.Features.Inmuebles;

public class ActualizarInmuebleCommandHandlerTests
{
    private readonly IInmuebleRepository _inmuebleRepo =
        Substitute.For<IInmuebleRepository>();

    private readonly IConjuntoRepository _conjuntoRepo =
        Substitute.For<IConjuntoRepository>();

    private readonly IUnitOfWork _uow =
        Substitute.For<IUnitOfWork>();

    private ActualizarInmuebleCommandHandler CrearHandler() =>
        new(_inmuebleRepo, _conjuntoRepo, _uow);

    [Fact]
    public async Task Handle_InmuebleExistente_DebeActualizarYGuardar()
    {
        var conjunto = CrearConjunto();
        var inmueble = CrearInmueble(conjunto.Id);

        ConfigurarInmueble(inmueble);
        ConfigurarConjunto(conjunto);

        ConfigurarSinDuplicado(
            conjunto.Id, "B", inmueble.Numero, inmueble.Id);

        var command = CrearCommand(
            inmueble.Id, conjunto.Id, "B");

        var result = await CrearHandler().Handle(
            command, CancellationToken.None);

        Assert.True(result.Exitoso);
        Assert.Equal(conjunto.Id, inmueble.ConjuntoId);
        Assert.Equal(4.25m, inmueble.Coeficiente);
        Assert.Equal(TipoInmueble.Local, inmueble.Tipo);
        Assert.Equal("B", inmueble.Torre);
        Assert.Equal("2", inmueble.Piso);

        await _inmuebleRepo.Received(1).ActualizarAsync(
            inmueble, Arg.Any<CancellationToken>());

        await _uow.Received(1).GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_InmuebleInexistente_DebeLanzarExcepcionSinGuardar()
    {
        var inmuebleId = Guid.NewGuid();

        _inmuebleRepo.ObtenerPorIdAsync(
            inmuebleId, Arg.Any<CancellationToken>())
            .Returns((Inmueble?)null);

        var command = CrearCommand(
            inmuebleId, Guid.NewGuid(), null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CrearHandler().Handle(
                command, CancellationToken.None));

        await _inmuebleRepo.DidNotReceive().ActualizarAsync(
            Arg.Any<Inmueble>(),
            Arg.Any<CancellationToken>());

        await _uow.DidNotReceive().GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ConjuntoInexistente_DebeLanzarNotFoundException()
    {
        var conjuntoId = Guid.NewGuid();
        var inmueble = CrearInmueble(Guid.NewGuid());

        ConfigurarInmueble(inmueble);

        _conjuntoRepo.ObtenerPorIdAsync(
            conjuntoId, Arg.Any<CancellationToken>())
            .Returns((Conjunto?)null);

        var command = CrearCommand(
            inmueble.Id, conjuntoId, null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CrearHandler().Handle(
                command, CancellationToken.None));

        await _inmuebleRepo.DidNotReceive().ActualizarAsync(
            Arg.Any<Inmueble>(),
            Arg.Any<CancellationToken>());

        await _uow.DidNotReceive().GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UbicacionDuplicada_DebeFallarSinGuardar()
    {
        var conjunto = CrearConjunto();
        var inmueble = CrearInmueble(conjunto.Id);

        ConfigurarInmueble(inmueble);
        ConfigurarConjunto(conjunto);

        _inmuebleRepo.ExisteInmuebleConUbicacionAsync(
            conjunto.Id,
            "B",
            inmueble.Numero,
            inmueble.Id,
            Arg.Any<CancellationToken>())
            .Returns(true);

        var command = CrearCommand(
            inmueble.Id, conjunto.Id, "B");

        var result = await CrearHandler().Handle(
            command, CancellationToken.None);

        Assert.False(result.Exitoso);
        Assert.Contains("Ya existe un inmueble", result.Error);

        await _inmuebleRepo.DidNotReceive().ActualizarAsync(
            Arg.Any<Inmueble>(),
            Arg.Any<CancellationToken>());

        await _uow.DidNotReceive().GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ConjuntoVacio_DebeFallarSinConsultarConjunto()
    {
        var inmueble = CrearInmueble(Guid.NewGuid());

        ConfigurarInmueble(inmueble);

        var command = CrearCommand(
            inmueble.Id, Guid.Empty, null);

        var result = await CrearHandler().Handle(
            command, CancellationToken.None);

        Assert.False(result.Exitoso);

        await _conjuntoRepo.DidNotReceive().ObtenerPorIdAsync(
            Arg.Any<Guid>(),
            Arg.Any<CancellationToken>());

        await _inmuebleRepo.DidNotReceive().ActualizarAsync(
            Arg.Any<Inmueble>(),
            Arg.Any<CancellationToken>());
    }


    [Fact]
    public async Task Handle_ReasignarAOtroConjunto_DebeActualizarConjuntoYGuardar()
    {
        var conjuntoOrigen = CrearConjunto();

        var conjuntoDestino = Conjunto.Crear(
            "Los Pinos",
            "800123456-1",
            "Carrera 50",
            "Bogotá");

        var inmueble = CrearInmueble(conjuntoOrigen.Id);

        ConfigurarInmueble(inmueble);
        ConfigurarConjunto(conjuntoDestino);

        ConfigurarSinDuplicado(
            conjuntoDestino.Id,
            "B",
            inmueble.Numero,
            inmueble.Id);

        var command = CrearCommand(
            inmueble.Id,
            conjuntoDestino.Id,
            "B");

        var result = await CrearHandler().Handle(
            command,
            CancellationToken.None);

        Assert.True(result.Exitoso);
        Assert.Equal(conjuntoDestino.Id, inmueble.ConjuntoId);

        await _inmuebleRepo.Received(1).ActualizarAsync(
            Arg.Is<Inmueble>(i =>
                i.ConjuntoId == conjuntoDestino.Id),
            Arg.Any<CancellationToken>());

        await _uow.Received(1).GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ReasignarAOtroConjuntoConDuplicado_DebeFallarSinGuardar()
    {
        var conjuntoOrigen = CrearConjunto();

        var conjuntoDestino = Conjunto.Crear(
            "Los Pinos",
            "800123456-1",
            "Carrera 50",
            "Bogotá");

        var inmueble = CrearInmueble(conjuntoOrigen.Id);

        ConfigurarInmueble(inmueble);
        ConfigurarConjunto(conjuntoDestino);

        _inmuebleRepo.ExisteInmuebleConUbicacionAsync(
            conjuntoDestino.Id,
            "B",
            inmueble.Numero,
            inmueble.Id,
            Arg.Any<CancellationToken>())
            .Returns(true);

        var command = CrearCommand(
            inmueble.Id,
            conjuntoDestino.Id,
            "B");

        var result = await CrearHandler().Handle(
            command,
            CancellationToken.None);

        Assert.False(result.Exitoso);
        Assert.Equal(conjuntoOrigen.Id, inmueble.ConjuntoId);

        await _inmuebleRepo.DidNotReceive().ActualizarAsync(
            Arg.Any<Inmueble>(),
            Arg.Any<CancellationToken>());

        await _uow.DidNotReceive().GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_TorreVaciaConDuplicado_DebeFallarSinGuardar()
    {
        var conjunto = CrearConjunto();
        var inmueble = CrearInmueble(conjunto.Id);

        ConfigurarInmueble(inmueble);
        ConfigurarConjunto(conjunto);

        _inmuebleRepo.ExisteInmuebleConUbicacionAsync(
            conjunto.Id,
            null,
            inmueble.Numero,
            inmueble.Id,
            Arg.Any<CancellationToken>())
            .Returns(true);

        var command = CrearCommand(
            inmueble.Id,
            conjunto.Id,
            "   ");

        var result = await CrearHandler().Handle(
            command,
            CancellationToken.None);

        Assert.False(result.Exitoso);

        await _inmuebleRepo.DidNotReceive().ActualizarAsync(
            Arg.Any<Inmueble>(),
            Arg.Any<CancellationToken>());

        await _uow.DidNotReceive().GuardarCambiosAsync(
            Arg.Any<CancellationToken>());
    }


    private static Conjunto CrearConjunto() =>
        Conjunto.Crear(
            "El Prado",
            "900123456-7",
            "Calle 123",
            "Bogotá");

    private static Inmueble CrearInmueble(Guid conjuntoId) =>
        Inmueble.Crear(
            conjuntoId,
            "101",
            TipoInmueble.Apartamento,
            3.5m,
            "A",
            "1");

    private void ConfigurarInmueble(Inmueble inmueble)
    {
        _inmuebleRepo.ObtenerPorIdAsync(
            inmueble.Id,
            Arg.Any<CancellationToken>())
            .Returns(inmueble);
    }

    private void ConfigurarConjunto(Conjunto conjunto)
    {
        _conjuntoRepo.ObtenerPorIdAsync(
            conjunto.Id,
            Arg.Any<CancellationToken>())
            .Returns(conjunto);
    }

    private void ConfigurarSinDuplicado(
        Guid conjuntoId,
        string? torre,
        string numero,
        Guid inmuebleId)
    {
        _inmuebleRepo.ExisteInmuebleConUbicacionAsync(
            conjuntoId,
            torre,
            numero,
            inmuebleId,
            Arg.Any<CancellationToken>())
            .Returns(false);
    }

    private static ActualizarInmuebleCommand CrearCommand(
        Guid inmuebleId,
        Guid conjuntoId,
        string? torre) =>
        new(
            inmuebleId,
            conjuntoId,
            4.25m,
            TipoInmueble.Local,
            torre,
            "2");
}
