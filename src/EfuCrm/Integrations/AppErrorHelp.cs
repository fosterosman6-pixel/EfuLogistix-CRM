using EfuCrm.Crm;

namespace EfuCrm.Integrations;

/// <summary>Turns the raw error of a failed read into plain words: what it means and what to do.</summary>
public static class AppErrorHelp
{
    public sealed record Help(string Meaning, string[] Steps);

    public static Help Explain(ProductApp app, string? raw)
    {
        var e = raw ?? "";
        var name = app == ProductApp.EfuChat ? "EfuChat" : "EfuLogistix";
        var keySetting = $"Apps__{app}__ErpKey";
        var urlSetting = $"Apps__{app}__SummaryUrl";

        if (e.Contains("401") || e.Contains("403") || e.Contains("Unauthorized") || e.Contains("Forbidden"))
            return new($"{name} said \"not allowed\". The back-office key saved here does not match the key {name} expects.",
            [$"Open the CRM settings in Azure and check {keySetting}.",
             app == ProductApp.EfuChat ? "It must be the original key. EfuChat only stores its fingerprint (hash)." : "It must be the same key the database function expects.",
             "Save, then press Check again."]);

        if (e.Contains("404") || e.Contains("Not Found"))
            return new($"The address for {name} does not exist (404). The setting points to a page that is not there.",
            [$"Check {urlSetting} and the people address next to it.",
             app == ProductApp.EfuChat ? "They end in /erp/summary and /erp/people." : "Copy the address again from the database settings.",
             "Save, then press Check again."]);

        if (e.Contains("429") || e.Contains("Too Many"))
            return new($"{name} is slowing us down because we asked too often (429).", ["Wait ten minutes and press Check again.", "If it keeps happening, tell the technical helper."]);

        if (e.Contains("500") || e.Contains("502") || e.Contains("503") || e.Contains("504") || e.Contains("Internal Server"))
            return new($"{name} had a problem on its own side (5xx). The key and address were accepted.",
            [app == ProductApp.EfuChat ? "The usual cause is a database search in EfuChat that needs an index. Ask the technical helper to check the EfuChat Worker logs." : "Ask the technical helper to check the database logs.",
             "Press Check again in a few minutes."]);

        if (e.Contains("timed out", StringComparison.OrdinalIgnoreCase) || e.Contains("canceled", StringComparison.OrdinalIgnoreCase) || e.Contains("A task was canceled"))
            return new($"{name} did not answer in time.", ["Check the internet connection of the CRM server.", "Press Check again in a few minutes."]);

        if (e.Contains("No such host", StringComparison.OrdinalIgnoreCase) || e.Contains("name or service not known", StringComparison.OrdinalIgnoreCase) || e.Contains("SSL", StringComparison.OrdinalIgnoreCase) || e.Contains("certificate", StringComparison.OrdinalIgnoreCase))
            return new($"The CRM could not reach {name}. The address may have a spelling mistake, or the other side is down.",
            [$"Check {urlSetting} for spelling.", "Press Check again."]);

        if (e.Contains("JSON", StringComparison.OrdinalIgnoreCase))
            return new($"{name} answered, but not in the shape the CRM expects.", [$"Ask the technical helper. The CRM and the {name} back-office link may be out of step."]);

        return new($"The CRM could not read {name}. The technical detail below says why.", ["Press Check again.", "If it keeps failing, send the technical detail to the technical helper."]);
    }
}
