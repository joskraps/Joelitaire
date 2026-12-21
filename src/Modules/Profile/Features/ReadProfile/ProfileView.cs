using Joelitaire.Modules.Solo;
using Joelitaire.Modules.Race;

namespace Joelitaire.Modules.Profile;

internal sealed record ProfileView(ModeResults Solo, ModeResults BotExhibition, ModeResults PlayerExhibition, RankedSoloSummary RankedSolo, CoopTotals PrivateCoop, CompetitionTotals SharedBoardCompetition);
