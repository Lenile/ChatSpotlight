using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using Dalamud.Utility;

namespace ChatSpotlight.Windows;

/// <summary>
/// Petit guide pas à pas pour créer l'onglet du chat du jeu qui reçoit les messages du groupe.
/// Le jeu ne laisse pas un plugin régler ses onglets sans risque : on guide, et on teste.
/// </summary>
public sealed class ChatTabGuide : Window
{
    private static readonly Vector4 Grey = new(0.6f, 0.6f, 0.6f, 1f);
    private static readonly Vector4 Green = new(0.5f, 0.9f, 0.5f, 1f);
    private static readonly Vector4 Accent = new(0.40f, 0.80f, 1.00f, 1f);

    private readonly Plugin plugin;
    private readonly bool[] done = new bool[4];
    private bool testSent;

    public ChatTabGuide(Plugin plugin)
        : base("ChatSpotlight##ChatTabGuide", ImGuiWindowFlags.AlwaysAutoResize)
    {
        this.plugin = plugin;
    }

    public override void PreDraw() => WindowName = Loc.T("guide_title") + "##ChatTabGuide";

    public override void Draw()
    {
        ImGui.PushTextWrapPos(ImGui.GetFontSize() * 32f);

        ImGui.TextWrapped(Loc.T("guide_intro"));
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        Step(0, "guide_step1");
        Step(1, "guide_step2");
        Step(2, "guide_step3");

        // Étape 4 : le test.
        Step(3, "guide_step4");
        ImGui.Indent();
        if (ImGui.Button(Loc.T("guide_send_test")))
        {
            SendTest();
            testSent = true;
        }

        if (testSent)
        {
            ImGui.SameLine();
            ImGui.TextColored(Grey, Loc.T("guide_test_sent"));
        }

        ImGui.Unindent();

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        var allDone = done[0] && done[1] && done[2] && done[3];
        if (allDone)
            ImGui.TextColored(Green, Loc.T("guide_all_done"));

        using (ImRaii.PushColor(ImGuiCol.Button, Accent with { W = 0.35f }, allDone))
        {
            if (ImGui.Button(allDone ? Loc.T("guide_finish") : Loc.T("guide_already_done")))
                Finish();
        }

        ImGui.SameLine();
        if (ImGui.Button(Loc.T("guide_later")))
            IsOpen = false;

        ImGui.Spacing();
        ImGui.TextColored(Grey, Loc.T("guide_reopen_hint"));

        ImGui.PopTextWrapPos();
    }

    private void Step(int index, string key)
    {
        using var id = ImRaii.PushId(index);
        ImGui.Checkbox("##done", ref done[index]);
        ImGui.SameLine();
        ImGui.TextColored(done[index] ? Grey : Accent, $"{index + 1}.");
        ImGui.SameLine();
        ImGui.TextWrapped(Loc.T(key));
        ImGui.Spacing();
    }

    /// <summary>Envoie un message dans le canal Écho, comme le ferait le groupe.</summary>
    private static void SendTest()
    {
        using var sb = new RentedSeStringBuilder();
        sb.PushColorRgba(Accent);
        sb.Append("[ChatSpotlight] ");
        sb.PopColor();
        sb.Append(Loc.T("guide_test_message"));

        Plugin.ChatGui.Print(new XivChatEntry
        {
            Type = Core.GameChat.CopyChannel,
            MessageBytes = sb.ToArray(),
        });
    }

    private void Finish()
    {
        plugin.Configuration.ChatTabGuideDone = true;
        plugin.SaveConfiguration();
        IsOpen = false;
    }
}
