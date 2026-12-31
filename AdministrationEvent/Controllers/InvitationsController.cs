using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using AdministrationEvent.Services;
using AdministrationEvent.Models;
using Application;
namespace AdministrationEvent.Controllers
{
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public class InvitationsController : Controller
    {
        private readonly InvitationStore store;
        private readonly InvitationDbContext db;
        private readonly IDataProtectionProvider dataProtection;
        public InvitationsController(InvitationStore store, InvitationDbContext db, IDataProtectionProvider dataProtection = null)
        { this.store = store; this.db = db; this.dataProtection = dataProtection; }

        [HttpGet("{slug:regex(^[[a-z0-9]]+(?:-[[a-z0-9]]+)*$)}")]
        public IActionResult Show(string slug)
        {
            var invitation = store.FindPublished(slug);
            if (invitation == null || invitation.SharingMode != "public") return NotFound();
            ViewData["PublicPath"] = "/" + invitation.Slug;
            PrepareSavedResponse(invitation);
            return View(invitation);
        }

        // Conserva los enlaces anteriores para quienes los hayan guardado, pero la URL
        // visible y canónica de las invitaciones públicas es /{slug}.
        [HttpGet("invitacion/{slug}")]
        public IActionResult LegacyShow(string slug)
        {
            var invitation = store.FindPublished(slug);
            return invitation != null && invitation.SharingMode == "public"
                ? RedirectPermanent("/" + invitation.Slug)
                : NotFound();
        }

        [HttpGet("{slug:regex(^[[a-z0-9]]+(?:-[[a-z0-9]]+)*$)}/acceso/{key}")]
        public IActionResult Shared(string slug, string key)
        {
            var invitation = store.FindPublished(slug);
            if (!IsValidShareKey(key) || invitation == null || invitation.SharingMode != "link" || !string.Equals(invitation.ShareKey, key, StringComparison.Ordinal)) return NotFound();
            ViewData["PublicPath"] = "/" + invitation.Slug + "/acceso/" + key;
            PrepareSavedResponse(invitation);
            return View("Show", invitation);
        }


        [HttpPost("{slug:regex(^[[a-z0-9]]+(?:-[[a-z0-9]]+)*$)}/asistencia"), ValidateAntiForgeryToken]
        public IActionResult Respond(string slug, RsvpForm form)
        {
            var invitation = store.FindPublished(slug);
            if (invitation == null || invitation.SharingMode != "public" || !invitation.RsvpEnabled) return NotFound();
            return HandleResponse(invitation, form, false, "/" + slug);
        }

        [HttpPost("invitacion/{slug}/asistencia"), ValidateAntiForgeryToken]
        public IActionResult LegacyRespond(string slug, RsvpForm form)
        {
            var invitation = store.FindPublished(slug);
            if (invitation == null || invitation.SharingMode != "public" || !invitation.RsvpEnabled) return NotFound();
            return HandleResponse(invitation, form, false, "/" + slug);
        }

        [HttpPost("{slug:regex(^[[a-z0-9]]+(?:-[[a-z0-9]]+)*$)}/acceso/{key}/asistencia"), ValidateAntiForgeryToken]
        public IActionResult SharedRespond(string slug, string key, RsvpForm form)
        {
            var invitation = store.FindPublished(slug);
            if (!IsValidShareKey(key) || invitation == null || invitation.SharingMode != "link" || !string.Equals(invitation.ShareKey, key, StringComparison.Ordinal) || !invitation.RsvpEnabled) return NotFound();
            return HandleResponse(invitation, form, false, "/" + slug + "/acceso/" + key);
        }

        [Authorize, HttpPost("admin/preview/{id:guid}/asistencia"), ValidateAntiForgeryToken]
        public IActionResult PreviewResponse(Guid id, RsvpForm form)
        {
            var invitation = store.Find(id);
            if (invitation == null || !invitation.RsvpEnabled) return NotFound();
            var denied = CheckAccess(invitation.Id);
            return denied ?? HandleResponse(invitation, form, true, "/admin/preview/" + invitation.Id);
        }

        private IActionResult CheckAccess(Guid id)
        {
            if (User.Identity?.IsAuthenticated != true) return Challenge();
            return new InvitationPermissions(db).CanView(User, id, DateTime.UtcNow) ? null : NotFound();
        }

        private static bool IsValidShareKey(string key) => !string.IsNullOrWhiteSpace(key) && Regex.IsMatch(key, "^[a-f0-9]{48}$");

        private string ResponseCookieName(InvitationConfiguration invitation) => "wedding_rsvp_" + invitation.Id.ToString("N");

        private GuestResponse FindSavedResponse(InvitationConfiguration invitation)
        {
            if (dataProtection == null || invitation.Theme.Layout != "wedding-v4" ||
                !Request.Cookies.TryGetValue(ResponseCookieName(invitation), out var token)) return null;
            try {
                var value = dataProtection.CreateProtector("WeddingRsvp", invitation.Id.ToString("N")).Unprotect(token);
                if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var responseId)) return null;
                return db.GuestResponses.Include(x => x.Companions)
                    .SingleOrDefault(x => x.Id == responseId && db.Invitations.Any(i => i.Id == x.InvitationId && i.PublicId == invitation.Id));
            } catch (CryptographicException) { return null; }
              catch (FormatException) { return null; }
        }

        private void PrepareSavedResponse(InvitationConfiguration invitation)
        {
            if (!invitation.RsvpEnabled) return;
            var response = FindSavedResponse(invitation);
            if (response == null) return;
            ViewData["SavedRsvp"] = response;
            ViewData["RsvpForm"] = RsvpForm.FromResponse(response);
            ViewData["RsvpEditMode"] = Request.Query["editar"] == "1";
        }

        private void ValidateResponseObject(object value, string prefix = "")
        {
            var errors = new List<ValidationResult>();
            Validator.TryValidateObject(value, new ValidationContext(value), errors, true);
            foreach (var error in errors)
                foreach (var member in error.MemberNames.DefaultIfEmpty("")) {
                    var key = prefix + member;
                    if (!ModelState.TryGetValue(key, out var state) || !state.Errors.Any(x => x.ErrorMessage == error.ErrorMessage))
                        ModelState.AddModelError(key, error.ErrorMessage);
                }
        }

        private IActionResult HandleResponse(InvitationConfiguration invitation, RsvpForm form, bool preview, string returnPath)
        {
            if (invitation.Theme.Layout == "wedding-v4" && form.Attending == false) {
                form.HasDietaryRestrictions = false;
                form.DietaryRestrictions = null;
            }
            form.NormalizeCompanions();
            ValidateResponseObject(form);
            if (form.UseCompanionDetails && form.Attending == true && form.HasCompanions)
                for (var i = 0; i < Math.Min(form.Companions.Count, 10); i++) {
                    if (form.Companions[i] == null) ModelState.AddModelError($"Companions[{i}]", "Completá los datos del acompañante.");
                    else ValidateResponseObject(form.Companions[i], $"Companions[{i}].");
                }
            if (invitation.Theme.Layout == "wedding-v4" && form.Attending == true && !form.HasDietaryRestrictions.HasValue)
                ModelState.AddModelError("HasDietaryRestrictions", "Indicá si tenés alguna restricción alimentaria.");
            if (!ModelState.IsValid)
            {
                if (preview) ViewData["Preview"] = true;
                ViewData["PublicPath"] = returnPath;
                ViewData["RsvpForm"] = form;
                return View("Show", invitation);
            }
            if (!preview)
            {
                var entity = db.Invitations.Single(x => x.PublicId == invitation.Id);
                var response = form.UseCompanionDetails ? FindSavedResponse(invitation) : null;
                if (response == null) {
                    response = new GuestResponse { InvitationId = entity.Id };
                    db.GuestResponses.Add(response);
                } else {
                    db.GuestResponseCompanions.RemoveRange(response.Companions);
                    response.Companions.Clear();
                }
                response.GuestId = GuestMatching.FindUnique(db, entity.Id, form.Name);
                response.Name = form.Name.Trim(); response.Contact = form.Contact?.Trim() ?? "";
                response.Attending = form.Attending.Value;
                response.GuestCount = form.Attending.Value ? form.GuestCount.Value : 0;
                response.DietaryRestrictions = form.HasDietaryRestrictions == false ? "" : form.DietaryRestrictions?.Trim() ?? "";
                response.SongRequest = form.SongRequest?.Trim() ?? ""; response.Notes = form.Notes?.Trim() ?? "";
                response.SubmittedAtUtc = DateTime.UtcNow;
                if (form.UseCompanionDetails && form.Attending == true)
                    response.Companions = form.Companions.Select(x => new GuestResponseCompanion {
                        Name = x.Name.Trim(), IsMinor = x.IsMinor, Age = x.IsMinor ? x.Age : null,
                        DietaryRestrictions = x.DietaryRestrictions?.Trim() ?? ""
                    }).ToList();
                db.SaveChanges();
                if (dataProtection != null && invitation.Theme.Layout == "wedding-v4") {
                    var token = dataProtection.CreateProtector("WeddingRsvp", invitation.Id.ToString("N"))
                        .Protect(response.Id.ToString(CultureInfo.InvariantCulture));
                    Response.Cookies.Append(ResponseCookieName(invitation), token, new CookieOptions {
                        HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Lax,
                        IsEssential = true, Path = "/" + invitation.Slug, Expires = DateTimeOffset.UtcNow.AddMonths(6)
                    });
                }
            }
            TempData["RsvpSuccess"] = preview ? "¡El formulario funciona! Esta prueba no se guardó porque estás en vista previa." : "¡Gracias! Recibimos tu respuesta.";
            return Redirect(returnPath + "#asistencia");
        }

        [Authorize, HttpGet("admin/preview/{id:guid}")]
        public IActionResult Preview(Guid id, bool spotifyTest = false)
        {
            var invitation = store.Find(id);
            if (invitation == null) return NotFound();
            var denied = CheckAccess(invitation.Id);
            if (denied != null) return denied;
            ViewData["Preview"] = true;
            if (User.IsInRole("Owner") && spotifyTest && invitation != null) { invitation.Theme.SpotifyTrackUrl = "https://open.spotify.com/track/2TD8Bhc5hFPKh52lFJ2Ec5"; }
            return invitation == null ? (IActionResult)NotFound() : View("Show", invitation);
        }
    }
}
