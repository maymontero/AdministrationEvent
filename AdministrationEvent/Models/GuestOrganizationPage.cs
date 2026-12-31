using System;
using System.Collections.Generic;
using System.Linq;
using AdministrationEvent.Services;
using Application;

namespace AdministrationEvent.Models
{
    public class OrganizationNavigation
    {
        public string View { get; set; } = "tables";
        public string Search { get; set; } = "";
        public string Filter { get; set; } = "all";
        public long? Tag { get; set; }
        public int Page { get; set; } = 1;
    }

    public class OrganizationTableRow
    {
        public SeatingTable Table { get; set; }
        public List<Guest> Guests { get; set; } = new();
        public int Planned { get; set; }
        public int Confirmed { get; set; }
        public int Available => Math.Max(0, Table.Capacity - Planned);
        public int Excess => Math.Max(0, Planned - Table.Capacity);
    }

    public class OrganizationTagRow
    {
        public GuestTag Tag { get; set; }
        public List<Guest> Guests { get; set; } = new();
        public int Planned { get; set; }
        public int Confirmed { get; set; }
    }

    public class OrganizationGuestRow
    {
        public GuestOrganizationPage Page { get; set; }
        public Guest Guest { get; set; }
        public string Scope { get; set; } = "";
        public bool AllowAssignment { get; set; } = true;
    }

    public class GuestOrganizationPage
    {
        public GuestOrganizationPage(GuestAdministration data)
        {
            Data = data;
            LatestResponses = data.LatestResponses;
            ActiveGuests = data.Guests.Where(x => !x.IsArchived && !x.IsWaitlisted).OrderBy(x => x.Name).ThenBy(x => x.Id).ToList();
            UnseatedGuests = ActiveGuests.Where(x => !x.TableId.HasValue && Planned(x) > 0).ToList();
            Tables = data.Tables.OrderBy(x => x.Name).ThenBy(x => x.Id).Select(table => {
                var guests = ActiveGuests.Where(x => x.TableId == table.Id).ToList();
                return new OrganizationTableRow { Table = table, Guests = guests, Planned = guests.Sum(Planned), Confirmed = guests.Sum(Confirmed) };
            }).ToList();
            Tags = data.Tags.OrderBy(x => x.Name).ThenBy(x => x.Id).Select(tag => {
                var guests = ActiveGuests.Where(x => HasTag(x, tag.Id)).ToList();
                return new OrganizationTagRow { Tag = tag, Guests = guests, Planned = guests.Sum(Planned), Confirmed = guests.Sum(Confirmed) };
            }).ToList();
        }

        public GuestAdministration Data { get; }
        public OrganizationNavigation Navigation { get; set; } = new();
        public List<Guest> ActiveGuests { get; }
        public List<Guest> UnseatedGuests { get; }
        public Dictionary<long, GuestResponse> LatestResponses { get; }
        public List<OrganizationTableRow> Tables { get; }
        public List<OrganizationTagRow> Tags { get; }
        public string Create { get; set; } = "";
        public const int PageSize = 20;
        public int Planned(Guest guest) => LatestResponses.TryGetValue(guest.Id, out var response) ? (response.Attending ? response.GuestCount : 0) : guest.InvitedCount;
        public int Confirmed(Guest guest) => LatestResponses.TryGetValue(guest.Id, out var response) && response.Attending ? response.GuestCount : 0;
        public string Status(Guest guest) => LatestResponses.TryGetValue(guest.Id, out var response) ? (response.Attending ? "Confirmado" : "No asiste") : "Por responder";
        public string StatusClass(Guest guest) => LatestResponses.TryGetValue(guest.Id, out var response) ? (response.Attending ? "yes" : "no") : "pending";
        public bool HasTag(Guest guest, long tagId) => Data.TagAssignments.Any(x => x.GuestId == guest.Id && x.TagId == tagId);
        private bool Matches(string text) => GuestMatching.NormalizeName(text).Contains(GuestMatching.NormalizeName(Navigation.Search));
        private bool MatchesGuest(Guest guest) => Matches(guest.Name) || (LatestResponses.TryGetValue(guest.Id, out var response) && response.Companions.Any(x => Matches(x.Name)));
        public IEnumerable<GuestTag> TagsFor(Guest guest) => Data.Tags.Where(tag => HasTag(guest, tag.Id));

        public IEnumerable<OrganizationTableRow> FilteredTables => Tables
            .Where(x => string.IsNullOrWhiteSpace(Navigation.Search) || Matches(x.Table.Name) || x.Guests.Any(MatchesGuest))
            .Where(x => !Navigation.Tag.HasValue || x.Guests.Any(g => HasTag(g, Navigation.Tag.Value)))
            .Where(x => Navigation.Filter != "available" || x.Available > 0)
            .Where(x => Navigation.Filter != "full" || x.Planned == x.Table.Capacity)
            .Where(x => Navigation.Filter != "excess" || x.Excess > 0)
            .Where(x => Navigation.Filter != "empty" || x.Planned == 0);

        public IEnumerable<Guest> FilteredUnseated => UnseatedGuests
            .Where(x => string.IsNullOrWhiteSpace(Navigation.Search) || MatchesGuest(x))
            .Where(x => !Navigation.Tag.HasValue || HasTag(x, Navigation.Tag.Value))
            .Where(x => Navigation.Filter != "confirmed" || Confirmed(x) > 0)
            .Where(x => Navigation.Filter != "pending" || !LatestResponses.ContainsKey(x.Id));

        public IEnumerable<OrganizationTagRow> FilteredTags => Tags
            .Where(x => string.IsNullOrWhiteSpace(Navigation.Search) || Matches(x.Tag.Name) || x.Guests.Any(MatchesGuest));

        public int TotalCount => Navigation.View == "tags" ? FilteredTags.Count() : Navigation.View == "unseated" ? FilteredUnseated.Count() : FilteredTables.Count();
        public int PageCount => Math.Max(1, (TotalCount + PageSize - 1) / PageSize);
        public int CurrentPage => Math.Clamp(Navigation.Page, 1, PageCount);
        public IEnumerable<OrganizationTableRow> PageTables => FilteredTables.Skip((CurrentPage - 1) * PageSize).Take(PageSize);
        public IEnumerable<OrganizationTagRow> PageTags => FilteredTags.Skip((CurrentPage - 1) * PageSize).Take(PageSize);
        public IEnumerable<Guest> PageUnseated => FilteredUnseated.Skip((CurrentPage - 1) * PageSize).Take(PageSize);
    }
}
