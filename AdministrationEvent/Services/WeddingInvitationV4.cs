using System;
using AdministrationEvent.Models;

namespace AdministrationEvent.Services
{
    // A separate preset keeps the previously approved invitations intact.
    public static class WeddingInvitationV4
    {
        public const string Slug = "zenia-y-diego-v4";
        public static readonly Guid SourceId = new Guid("57b94bbb-60f6-4b62-9a3c-659531e27914");
        public static InvitationConfiguration Create() => new InvitationConfiguration
        {
            Title = "Zenia & Diego · Diseño V4",
            Slug = Slug,
            Hosts = "Zenia & Diego",
            AssetCollection = "zenia-diego",
            Date = new DateTime(2027, 4, 3, 16, 0, 0),
            HasConfirmedTime = true,
            ShowCountdown = true,
            RsvpEnabled = true,
            Message = "¡Nos casamos!",
            CoverImageUrl = "/images/zenia-diego/v4/bodega.jpg",
            Theme = new InvitationTheme
            {
                Layout = "wedding-v4", Background = "#FBF7EA", Text = "#4C5732",
                Secondary = "#4C5732", Accent = "#BF704B", Highlight = "#F3D970",
                HeadingFont = "Gloock, Georgia, serif",
                BodyFont = "'Source Sans 3', Arial, sans-serif", FontSize = 16, ContentWidth = 780
            },
            Sections = new System.Collections.Generic.List<InvitationSection>
            {
                new InvitationSection
                {
                    Title = "Ceremonia religiosa", DisplayMode = "art-above",
                    Content = "Parroquia Nuestra Señora\ndel Sagrado Corazón\n\nJosé Ellauri 408, Montevideo",
                    ImageUrl = "/images/zenia-diego/v4/sagrada-familia.png", LinkLabel = "¿Cómo ir?",
                    LinkUrl = "https://www.google.com/maps/search/?api=1&query=Parroquia+Nuestra+Se%C3%B1ora+del+Sagrado+Coraz%C3%B3n+Jos%C3%A9+Ellauri+408+Montevideo"
                },
                new InvitationSection
                {
                    Title = "Celebración", DisplayMode = "backdrop",
                    Content = "Luego de la ceremonia religiosa\nlos esperamos en\nBodega Spinoglio\n\nAvenida Don Pedro de Mendoza 8238,\nMontevideo.",
                    ImageUrl = "/images/zenia-diego/v4/baile.png", LinkLabel = "¿Cómo ir?",
                    LinkUrl = "https://www.google.com/maps/search/?api=1&query=Bodega+Spinoglio+Avenida+Don+Pedro+de+Mendoza+8238+Montevideo"
                },
                new InvitationSection { Title = "Dress code", Content = "Formal" },
                new InvitationSection
                {
                    Title = "Regalos", DisplayMode = "art-above", ImageUrl = "/images/zenia-diego/v4/perras-con-regalo.png",
                    Content = "Banco Santander · Cuenta en USD\nTitular: Zenia Zaballa Lotito\n\nDesde Santander\n7003513658\nSucursal 19 - Carrasco\n\nDesde otros bancos\n0019007003513658"
                }
            }
        };
    }
}
