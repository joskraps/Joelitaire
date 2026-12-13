using Joelitaire.Modules.Solo;

namespace Joelitaire.Modules.Profile;

internal sealed record ProfileView(ModeResults Solo, ModeResults BotExhibition, ModeResults PlayerExhibition, RankedSoloSummary RankedSolo);
