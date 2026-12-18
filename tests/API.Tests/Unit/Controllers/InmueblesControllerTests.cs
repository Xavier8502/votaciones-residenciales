
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using VotacionesResidenciales.API.Controllers;
using VotacionesResidenciales.Application.Common.Models;
using VotacionesResidenciales.Application.Features.Inmuebles.Commands.ActualizarInmueble;
using VotacionesResidenciales.Application.Features.Inmuebles.Commands.CrearInmueble;
using VotacionesResidenciales.Application.Features.Inmuebles.Queries.ObtenerInmuebles;
using VotacionesResidenciales.Domain.Entities;
using VotacionesResidenciales.Domain.Enums;
using VotacionesResidenciales.Domain.Interfaces.Repositories;
using Xunit;

namespace VotacionesResidenciales.API.Tests.Unit.Controllers;

public class InmueblesControllerTests
{
    private static readonly Guid AdminId =
        Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private static readonly Guid ConjuntoOrigenId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static readonly Guid ConjuntoDestinoId =
        Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static readonly Guid InmuebleId =
        Guid.Parse("33333333-3333-3333-3333-333333333333");

    private sealed class TestContext
    {
        public IMediator Mediator { get; } = Substitute.For<IMediator>();
        public IAdminConjuntoRepository AdminRepository { get; } =
            Substitute.For<IAdminConjuntoRepository>();
        public IConjuntoRepository ConjuntoRepository { get; } =
            Substitute.For<IConjuntoRepository>();
        public IInmuebleRepository InmuebleRepository { get; } =
            Substitute.For<IInmuebleRepository>();

        public InmueblesController Controller { get; }

        public TestContext(string role, Guid? userId = null)
        {
            Controller = new InmueblesController(
                Mediator,
                AdminRepository,
                ConjuntoRepository,
                InmuebleRepository);

            var claims = new List<Claim>
            {
                new(ClaimTypes.Role, role)
            };

            if (userId.HasValue)
            {
                claims.Add(new Claim(
                    ClaimTypes.NameIdentifier,
                    userId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(
                claims,
                authenticationType: "Test");

            Controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(identity)
                }
            };
        }
    }

    private static TestContext CrearContexto(
        string rol = "AdminConjunto",
        Guid? userId = null)
    {
        return new TestContext(rol, userId ?? AdminId);
    }

    private static Inmueble CrearInmueble(
        Guid? conjuntoId = null)
    {
        return Inmueble.Crear(
            conjuntoId ?? ConjuntoOrigenId,
            "101",
            TipoInmueble.Apartamento,
            5.5m,
            "Torre A",
            "1");
    }

    private static CrearInmuebleCommand CrearComandoCrear(
        Guid? conjuntoId = null)
    {
        return new CrearInmuebleCommand(
            conjuntoId ?? ConjuntoOrigenId,
            "102",
            TipoInmueble.Apartamento,
            5.5m,
            "Torre A",
            "1");
    }

    private static ActualizarInmuebleCommand CrearComandoActualizar(
        Guid? inmuebleId = null,
        Guid? conjuntoId = null)
    {
        return new ActualizarInmuebleCommand(
            inmuebleId ?? InmuebleId,
            conjuntoId ?? ConjuntoOrigenId,
            6.0m,
            TipoInmueble.Apartamento,
            "Torre B",
            "2");
    }

    // -------------------------------------------------------
    // GET: Obtener inmuebles por conjunto
    // -------------------------------------------------------

    [Fact]
    public async Task ObtenerPorConjunto_SuperAdmin_DebeRetornarOk()
    {
        var sut = CrearContexto("SuperAdmin");

        sut.Mediator
            .Send(Arg.Any<ObtenerInmueblesQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result<List<InmuebleDto>>.Exito([])));

        var response = await sut.Controller.ObtenerPorConjunto(
            ConjuntoOrigenId,
            null,
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(response);

        await sut.AdminRepository
            .DidNotReceive()
            .TieneAsignacionActivaAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ObtenerPorConjunto_AdminConjuntoConAsignacion_DebeRetornarOk()
    {
        var sut = CrearContexto();

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.Mediator
            .Send(Arg.Any<ObtenerInmueblesQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result<List<InmuebleDto>>.Exito([])));

        var response = await sut.Controller.ObtenerPorConjunto(
            ConjuntoOrigenId,
            null,
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(response);
    }

    [Fact]
    public async Task ObtenerPorConjunto_AdminConjuntoSinAsignacion_DebeRetornarForbid()
    {
        var sut = CrearContexto();

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(false);

        var response = await sut.Controller.ObtenerPorConjunto(
            ConjuntoOrigenId,
            null,
            CancellationToken.None);

        Assert.IsType<ForbidResult>(response);

        await sut.Mediator
            .DidNotReceive()
            .Send(
                Arg.Any<ObtenerInmueblesQuery>(),
                Arg.Any<CancellationToken>());
    }

    // -------------------------------------------------------
    // POST: Crear inmueble
    // -------------------------------------------------------

    [Fact]
    public async Task Crear_AdminConjuntoConAsignacion_DebeRetornarCreated()
    {
        var sut = CrearContexto();
        var command = CrearComandoCrear();
        var inmuebleId = Guid.NewGuid();

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.Mediator
            .Send(Arg.Any<CrearInmuebleCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result<Guid>.Exito(inmuebleId)));

        var response = await sut.Controller.Crear(
            command,
            CancellationToken.None);

        var created = Assert.IsType<CreatedResult>(response);
        Assert.NotNull(created.Value);
    }

    [Fact]
    public async Task Crear_AdminConjuntoSinAsignacion_DebeRetornarForbid()
    {
        var sut = CrearContexto();
        var command = CrearComandoCrear();

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(false);

        var response = await sut.Controller.Crear(
            command,
            CancellationToken.None);

        Assert.IsType<ForbidResult>(response);

        await sut.Mediator
            .DidNotReceive()
            .Send(
                Arg.Any<CrearInmuebleCommand>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Crear_CuandoMediatRFalla_DebeRetornarBadRequest()
    {
        var sut = CrearContexto();
        var command = CrearComandoCrear();

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.Mediator
            .Send(Arg.Any<CrearInmuebleCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result<Guid>.Fallo("El inmueble ya existe.")));

        var response = await sut.Controller.Crear(
            command,
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(response);
    }

    // -------------------------------------------------------
    // PUT: Actualizar y reasignar inmueble
    // -------------------------------------------------------

    [Fact]
    public async Task Actualizar_CuandoIdDeRutaNoCoincide_DebeRetornarBadRequest()
    {
        var sut = CrearContexto();
        var command = CrearComandoActualizar();

        var response = await sut.Controller.Actualizar(
            Guid.NewGuid(),
            command,
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(response);

        await sut.InmuebleRepository
            .DidNotReceive()
            .ObtenerPorIdAsync(
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_CuandoInmuebleNoExiste_DebeRetornarNotFound()
    {
        var sut = CrearContexto();
        var command = CrearComandoActualizar();

        sut.InmuebleRepository
            .ObtenerPorIdAsync(
                InmuebleId,
                Arg.Any<CancellationToken>())
            .Returns((Inmueble?)null);

        var response = await sut.Controller.Actualizar(
            InmuebleId,
            command,
            CancellationToken.None);

        Assert.IsType<NotFoundResult>(response);
    }

    [Fact]
    public async Task Actualizar_AdminConjuntoConAccesoOrigenYDestino_DebeRetornarNoContent()
    {
        var sut = CrearContexto();
        var command = CrearComandoActualizar(
            conjuntoId: ConjuntoDestinoId);

        var inmueble = CrearInmueble();

        sut.InmuebleRepository
            .ObtenerPorIdAsync(
                InmuebleId,
                Arg.Any<CancellationToken>())
            .Returns(inmueble);

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoDestinoId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.Mediator
            .Send(Arg.Any<ActualizarInmuebleCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Exito()));

        var response = await sut.Controller.Actualizar(
            InmuebleId,
            command,
            CancellationToken.None);

        Assert.IsType<NoContentResult>(response);

        await sut.AdminRepository
            .Received(1)
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>());

        await sut.AdminRepository
            .Received(1)
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoDestinoId,
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_AdminSinAccesoAlConjuntoOrigen_DebeRetornarForbid()
    {
        var sut = CrearContexto();
        var command = CrearComandoActualizar(
            conjuntoId: ConjuntoDestinoId);

        sut.InmuebleRepository
            .ObtenerPorIdAsync(
                InmuebleId,
                Arg.Any<CancellationToken>())
            .Returns(CrearInmueble());

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(false);

        var response = await sut.Controller.Actualizar(
            InmuebleId,
            command,
            CancellationToken.None);

        Assert.IsType<ForbidResult>(response);

        await sut.Mediator
            .DidNotReceive()
            .Send(
                Arg.Any<ActualizarInmuebleCommand>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_AdminSinAccesoAlConjuntoDestino_DebeRetornarForbid()
    {
        var sut = CrearContexto();
        var command = CrearComandoActualizar(
            conjuntoId: ConjuntoDestinoId);

        sut.InmuebleRepository
            .ObtenerPorIdAsync(
                InmuebleId,
                Arg.Any<CancellationToken>())
            .Returns(CrearInmueble());

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoDestinoId,
                Arg.Any<CancellationToken>())
            .Returns(false);

        var response = await sut.Controller.Actualizar(
            InmuebleId,
            command,
            CancellationToken.None);

        Assert.IsType<ForbidResult>(response);

        await sut.Mediator
            .DidNotReceive()
            .Send(
                Arg.Any<ActualizarInmuebleCommand>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_SuperAdmin_DebePermitirReasignacion()
    {
        var sut = CrearContexto("SuperAdmin");
        var command = CrearComandoActualizar(
            conjuntoId: ConjuntoDestinoId);

        sut.InmuebleRepository
            .ObtenerPorIdAsync(
                InmuebleId,
                Arg.Any<CancellationToken>())
            .Returns(CrearInmueble());

        sut.Mediator
            .Send(Arg.Any<ActualizarInmuebleCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Exito()));

        var response = await sut.Controller.Actualizar(
            InmuebleId,
            command,
            CancellationToken.None);

        Assert.IsType<NoContentResult>(response);

        await sut.AdminRepository
            .DidNotReceive()
            .TieneAsignacionActivaAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Actualizar_CuandoMediatRFalla_DebeRetornarBadRequest()
    {
        var sut = CrearContexto();
        var command = CrearComandoActualizar();

        sut.InmuebleRepository
            .ObtenerPorIdAsync(
                InmuebleId,
                Arg.Any<CancellationToken>())
            .Returns(CrearInmueble());

        sut.AdminRepository
            .TieneAsignacionActivaAsync(
                AdminId,
                ConjuntoOrigenId,
                Arg.Any<CancellationToken>())
            .Returns(true);

        sut.Mediator
            .Send(Arg.Any<ActualizarInmuebleCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Fallo("No fue posible actualizar el inmueble.")));

        var response = await sut.Controller.Actualizar(
            InmuebleId,
            command,
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(response);
    }
}
