using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using AdministrationEvent.Services;
namespace AdministrationEvent.Models
{
    public class GuestEditor
    {
        public long Id { get; set; }
        public long? TableId { get; set; }
        public List<long> TagIds { get; set; } = new();
        public bool IsWaitlisted { get; set; }
        [Required(ErrorMessage = "Ingresá el nombre del invitado o familia."), StringLength(120)] public string Name { get; set; }
        [StringLength(200)] public string Contact { get; set; }
        [Range(1, 10, ErrorMessage = "Indicá entre 1 y 10 personas.")] public int InvitedCount { get; set; } = 1;
        [StringLength(500)] public string Notes { get; set; }
    }
    public class GuestAdministration
    {
        public InvitationConfiguration Invitation { get; set; }
        public List<Application.Guest> Guests { get; set; } = new();
        public List<Application.GuestResponse> Responses { get; set; } = new();
        public GuestEditor Editor { get; set; } = new();
        public List<Application.GuestTag> Tags { get; set; } = new();
        public List<Application.SeatingTable> Tables { get; set; } = new();
        public List<Application.GuestTagAssignment> TagAssignments { get; set; } = new();
        public long? Tag { get; set; }
        public long? Table { get; set; }
        public string Search { get; set; } = "";
        public string Status { get; set; } = "active";
        public string View { get; set; } = "guests";
        public string ResponseStatus { get; set; } = "all";
        public int PageNumber { get; set; } = 1;
        public bool ShowEditor { get; set; }
        public const int PageSize = 20;

        public Dictionary<long, Application.GuestResponse> LatestResponses => Responses
            .Where(x => x.GuestId.HasValue).OrderByDescending(x => x.SubmittedAtUtc).ThenByDescending(x => x.Id)
            .GroupBy(x => x.GuestId.Value).ToDictionary(x => x.Key, x => x.First());

        private bool Matches(string text) => GuestMatching.NormalizeName(text).Contains(GuestMatching.NormalizeName(Search));

        public IEnumerable<Application.Guest> FilteredGuests {
            get {
                var latest = LatestResponses;
                return Guests.Where(x => Status == "archived" ? x.IsArchived : Status == "waitlist" ? !x.IsArchived && x.IsWaitlisted : !x.IsArchived && !x.IsWaitlisted)
                    .Where(x => string.IsNullOrWhiteSpace(Search) || Matches(x.Name) || Matches(x.Contact) ||
                        (latest.TryGetValue(x.Id, out var response) && response.Companions.Any(c => Matches(c.Name))))
                    .Where(x => !Tag.HasValue || TagAssignments.Any(a => a.GuestId == x.Id && a.TagId == Tag))
                    .Where(x => !Table.HasValue || (Table == 0 ? !x.TableId.HasValue : x.TableId == Table))
                    .Where(x => Status != "pending" || !latest.ContainsKey(x.Id))
                    .Where(x => Status != "yes" || (latest.TryGetValue(x.Id, out var response) && response.Attending))
                    .Where(x => Status != "no" || (latest.TryGetValue(x.Id, out var response) && !response.Attending))
                    .OrderBy(x => x.Name).ThenBy(x => x.Id);
            }
        }

        public IEnumerable<Application.GuestResponse> FilteredResponses => Responses
            .Where(x => string.IsNullOrWhiteSpace(Search) || Matches(x.Name) || Matches(x.Contact) || x.Companions.Any(c => Matches(c.Name)))
            .Where(x => ResponseStatus != "unlinked" || !x.GuestId.HasValue)
            .Where(x => ResponseStatus != "linked" || x.GuestId.HasValue)
            .Where(x => ResponseStatus != "yes" || x.Attending)
            .Where(x => ResponseStatus != "no" || !x.Attending)
            .OrderByDescending(x => x.SubmittedAtUtc).ThenByDescending(x => x.Id);

        public int TotalCount => View == "responses" ? FilteredResponses.Count() : FilteredGuests.Count();
        public int PageCount => System.Math.Max(1, (TotalCount + PageSize - 1) / PageSize);
        public int CurrentPage => System.Math.Clamp(PageNumber, 1, PageCount);
        public IEnumerable<Application.Guest> PageGuests => FilteredGuests.Skip((CurrentPage - 1) * PageSize).Take(PageSize);
        public IEnumerable<Application.GuestResponse> PageResponses => FilteredResponses.Skip((CurrentPage - 1) * PageSize).Take(PageSize);
    }
}
