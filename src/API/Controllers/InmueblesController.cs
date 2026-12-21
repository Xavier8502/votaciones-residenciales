using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using VotacionesResidenciales.Domain.Interfaces.Repositories;
using VotacionesResidenciales.Application.Features.Inmuebles.Commands.ActualizarInmueble;
using VotacionesResidenciales.Application.Features.Inmuebles.Commands.CrearInmueble;
using VotacionesResidenciales.Application.Features.Inmuebles.Queries.ObtenerInmuebles;
using VotacionesResidenciales.Domain.Enums;

namespace VotacionesResidenciales.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class InmueblesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IAdminConjuntoRepository _adminRepo;
        private readonly IConjuntoRepository _conjuntoRepo;
        private readonly IInmuebleRepository _inmuebleRepo;

        public InmueblesController(
            IMediator mediator,
            IAdminConjuntoRepository adminRepo,
            IConjuntoRepository conjuntoRepo,
            IInmuebleRepository inmuebleRepo)
        {
            _mediator = mediator;
            _adminRepo = adminRepo;
            _conjuntoRepo = conjuntoRepo;
            _inmuebleRepo = inmuebleRepo;
        }

        private bool EsSuperAdmin => User.IsInRole("SuperAdmin");

        private Guid AdminId => Guid.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : Guid.Empty;

        private async Task<bool> PuedeAdministrarConjuntoAsync(Guid conjuntoId, CancellationToken ct)
            => EsSuperAdmin || (AdminId != Guid.Empty &&
                await _adminRepo.TieneAsignacionActivaAsync(AdminId, conjuntoId, ct));

        [HttpGet("conjuntos-disponibles")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ObtenerConjuntosDisponibles(CancellationToken ct)
        {
            if (EsSuperAdmin)
            {
                var todos = await _conjuntoRepo.ObtenerTodosAsync(ct);
                return Ok(todos.Where(c => c.Activo)
                    .OrderBy(c => c.Nombre)
                    .Select(c => new { id = c.Id, nombre = c.Nombre }));
            }

            if (AdminId == Guid.Empty)
                return Forbid();

            var conjuntos = await _adminRepo.ObtenerConjuntosActivosAsignadosAsync(AdminId, ct);
            return Ok(conjuntos.Select(c => new { id = c.Id, nombre = c.Nombre }));
        }

        /// <summary>Obtener inmuebles por conjunto</summary>
        [HttpGet("conjunto/{conjuntoId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ObtenerPorConjunto(
            Guid conjuntoId,
            [FromQuery] TipoInmueble? tipo,
            CancellationToken ct)
        {
            if (!await PuedeAdministrarConjuntoAsync(conjuntoId, ct))
                return Forbid();

            var result = await _mediator.Send(
                new ObtenerInmueblesQuery(conjuntoId, tipo), ct);

            return Ok(result.Datos);
        }

        /// <summary>Crear inmueble</summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Crear(
            [FromBody] CrearInmuebleCommand command,
            CancellationToken ct)
        {
            if (!await PuedeAdministrarConjuntoAsync(command.ConjuntoId, ct))
                return Forbid();

            var result = await _mediator.Send(command, ct);

            if (!result.Exitoso)
                return BadRequest(new { result.Error });

            return Created(string.Empty, new { Id = result.Datos });
        }

        /// <summary>Actualizar inmueble</summary>
        [HttpPut("{id:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Actualizar(
            Guid id,
            [FromBody] ActualizarInmuebleCommand command,
            CancellationToken ct)
        {
            if (id != command.Id)
                return BadRequest(new { Error = "El Id no coincide." });

            var inmueble = await _inmuebleRepo.ObtenerPorIdAsync(id, ct);
            if (inmueble is null)
                return NotFound();

            if (!await PuedeAdministrarConjuntoAsync(inmueble.ConjuntoId, ct) ||
                !await PuedeAdministrarConjuntoAsync(command.ConjuntoId, ct))
                return Forbid();

            var result = await _mediator.Send(command, ct);

            if (!result.Exitoso)
                return BadRequest(new { result.Error });

            return NoContent();
        }
    }
}
