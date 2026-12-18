using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using VotacionesResidenciales.Application.Common.Exceptions;
using VotacionesResidenciales.Application.Common.Models;
using VotacionesResidenciales.Domain.Entities;
using VotacionesResidenciales.Domain.Interfaces;
using VotacionesResidenciales.Domain.Interfaces.Repositories;

namespace VotacionesResidenciales.Application.Features.Inmuebles.Commands.ActualizarInmueble
{
    public class ActualizarInmuebleCommandHandler
    : IRequestHandler<ActualizarInmuebleCommand, Result>
    {
        private readonly IInmuebleRepository _inmuebleRepo;
        private readonly IConjuntoRepository _conjuntoRepo;
        private readonly IUnitOfWork _uow;

        public ActualizarInmuebleCommandHandler(
            IInmuebleRepository inmuebleRepo,
            IConjuntoRepository conjuntoRepo,
            IUnitOfWork uow)
        {
            _inmuebleRepo = inmuebleRepo;
            _conjuntoRepo = conjuntoRepo;
            _uow = uow;
        }

        public async Task<Result> Handle(
            ActualizarInmuebleCommand request,
            CancellationToken ct)
        {
            var inmueble = await _inmuebleRepo
                .ObtenerPorIdAsync(request.Id, ct);

            if (inmueble is null)
                throw new NotFoundException(nameof(Inmueble), request.Id);

            if (request.ConjuntoId == Guid.Empty)
                return Result.Fallo("Debe seleccionar un conjunto.");

            var conjunto = await _conjuntoRepo
                .ObtenerPorIdAsync(request.ConjuntoId, ct);

            if (conjunto is null)
                throw new NotFoundException(nameof(Conjunto), request.ConjuntoId);

            var torre = string.IsNullOrWhiteSpace(request.Torre)
                ? null
                : request.Torre.Trim();

            var existeDuplicado =
                await _inmuebleRepo.ExisteInmuebleConUbicacionAsync(
                    request.ConjuntoId,
                    torre,
                    inmueble.Numero.Trim(),
                    inmueble.Id,
                    ct);

            if (existeDuplicado)
            {
                return Result.Fallo(
                    "Ya existe un inmueble con el mismo número en esa torre y conjunto.");
            }

            inmueble.CambiarConjunto(request.ConjuntoId);

            inmueble.Actualizar(
                request.Coeficiente,
                request.Tipo,
                torre,
                request.Piso);

            await _inmuebleRepo.ActualizarAsync(inmueble, ct);
            await _uow.GuardarCambiosAsync(ct);

            return Result.Exito();
        }

    }
}
