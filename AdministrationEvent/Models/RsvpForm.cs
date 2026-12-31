using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
namespace AdministrationEvent.Models
{
    public class RsvpForm : IValidatableObject
    {
        [Required(ErrorMessage = "Ingresá tu nombre."), StringLength(120)] public string Name { get; set; }
        [StringLength(200)] public string Contact { get; set; }
        [Required(ErrorMessage = "Indicá si vas a asistir.")] public bool? Attending { get; set; }
        [Range(1, 10, ErrorMessage = "Indicá entre 1 y 10 personas.")] public int? GuestCount { get; set; }
        public bool? HasDietaryRestrictions { get; set; }
        [StringLength(500)] public string DietaryRestrictions { get; set; }
        [StringLength(200)] public string SongRequest { get; set; }
        [StringLength(500)] public string Notes { get; set; }
        public bool UseCompanionDetails { get; set; }
        public bool HasCompanions { get; set; }
        public List<RsvpCompanionForm> Companions { get; set; } = new();

        public void NormalizeCompanions()
        {
            Companions ??= new();
            if (!UseCompanionDetails) return;
            if (Attending != true || !HasCompanions) Companions.Clear();
            foreach (var companion in Companions.Where(x => x != null && !x.IsMinor)) companion.Age = null;
            GuestCount = Attending == true ? 1 + Companions.Count : null;
        }

        public static RsvpForm FromResponse(Application.GuestResponse response)
        {
            var companions = response.Companions.OrderBy(x => x.Id).Select(x => new RsvpCompanionForm {
                Name = x.Name, IsMinor = x.IsMinor, Age = x.Age, DietaryRestrictions = x.DietaryRestrictions
            }).ToList();
            // Older group responses have a total but no individual names yet.
            if (companions.Count == 0 && response.Attending)
                for (var i = 1; i < response.GuestCount; i++) companions.Add(new RsvpCompanionForm());
            return new RsvpForm {
                Name = response.Name, Contact = response.Contact, Attending = response.Attending,
                GuestCount = response.Attending ? response.GuestCount : null,
                HasDietaryRestrictions = !string.IsNullOrWhiteSpace(response.DietaryRestrictions),
                DietaryRestrictions = response.DietaryRestrictions, SongRequest = response.SongRequest, Notes = response.Notes,
                UseCompanionDetails = true, HasCompanions = companions.Count > 0, Companions = companions
            };
        }
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Attending == true && !UseCompanionDetails && !GuestCount.HasValue)
                yield return new ValidationResult("Indicá cuántas personas asistirán en total, incluyéndote.", new[] { nameof(GuestCount) });
            if (Attending != false && HasDietaryRestrictions == true && string.IsNullOrWhiteSpace(DietaryRestrictions))
                yield return new ValidationResult("Contanos cuáles son tus restricciones alimentarias.", new[] { nameof(DietaryRestrictions) });
            if (UseCompanionDetails && Attending == true && HasCompanions) {
                if (Companions == null || Companions.Count == 0)
                    yield return new ValidationResult("Agregá a la persona que viene contigo o elegí No.", new[] { nameof(Companions) });
                if (Companions?.Count > 9)
                    yield return new ValidationResult("Podés confirmar hasta 10 personas en total, incluyéndote.", new[] { nameof(Companions) });
            }
        }
    }
    public class RsvpCompanionForm : IValidatableObject
    {
        [Required(ErrorMessage = "Ingresá el nombre y apellido del acompañante."), StringLength(120)]
        public string Name { get; set; }
        public bool IsMinor { get; set; }
        [Range(0, 17, ErrorMessage = "Indicá una edad entre 0 y 17 años.")]
        public int? Age { get; set; }
        [StringLength(500)] public string DietaryRestrictions { get; set; }
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (IsMinor && !Age.HasValue)
                yield return new ValidationResult("Indicá la edad del menor al día de la fiesta.", new[] { nameof(Age) });
        }
    }
    public class GuestResponseList
    {
        public InvitationConfiguration Invitation { get; set; }
        public List<Application.GuestResponse> Responses { get; set; }
    }
}
