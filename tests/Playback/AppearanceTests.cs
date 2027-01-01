using LunaPlayer.Actions;
using LunaPlayer.Configuration.Models;
using LunaPlayer.Tests.Infrastructure;
using LunaPlayer.UI;
using LunaPlayer.UI.Services;
using WxSharp;

namespace LunaPlayer.Tests.Playback;

[TestClass, DoNotParallelize]
public sealed class AppearanceTests
{
    [TestMethod, TestCategory("Integration")]
    [DataRow(false)]
    [DataRow(true)]
    public void MainWindowBarsAndDialogAppearanceUseNativeControls(bool separateArea)
    {
        var layout = separateArea ? VideoLayout.SeparateArea : VideoLayout.CurrentWindow;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                NativeHost.Initialize();
                using var app = new App();
                using var main = new MainFrame(false, layout);
                Assert.AreEqual(layout == VideoLayout.CurrentWindow, main.NativeHandle == main.VideoHandle);
                var settings = new AppearanceSettings();
                main.Initialize(new ShortcutManager(ActionRegistry.All), ActionRegistry.All, new WxDispatcher(),
                    new LunaPlayer.Recording.AudioCatalog(), [], new([], [], []), settings);
                main.Show();
                var frame = app.Windows.OfType<Frame>().Single();
                Assert.IsNotNull(frame.ToolBar);
                Assert.IsNotNull(frame.StatusBar);
                using var originalToolbarFont = frame.ToolBar.Font;
                main.SetPlaybackStatus(new("Example track", "Playing", 30, 90, 120, 2, 10, 75, 1.25));
                Assert.AreEqual("Example track", frame.StatusBar.GetText());
                StringAssert.Contains(frame.StatusBar.GetText(2), "00:30");
                StringAssert.Contains(frame.StatusBar.GetText(5), "2/10");
                settings.ShowToolbar = settings.ShowStatusBar = false;
                settings.UseCustomColors = true;
                settings.BackgroundColor = "#102030";
                settings.TextColor = "#F0F0F0";
                settings.AccentColor = "#0088AA";
                settings.TextSize = 14;
                main.ApplyAppearance(settings);
                Assert.IsFalse(frame.ToolBar.IsShownOnScreen);
                Assert.IsFalse(frame.StatusBar.IsShownOnScreen);
                using var dialog = new Dialog(frame, title: "Appearance check");
                using var text = new TextCtrl(dialog);
                using var font = text.Font;
                Assert.AreEqual(14, font.PointSize);
                if (!ThemeService.IsHighContrast())
                    Assert.AreEqual(Colour.Parse("#102030"), text.BackgroundColour);
                var appearance = new LunaPlayer.UI.Preferences.AppearancePreferences(dialog, settings);
                var subtitleSettings = new SubtitleSettings();
                var subtitles = new LunaPlayer.UI.Preferences.SubtitlePreferences(dialog, subtitleSettings);
                foreach (var page in new LunaPlayer.UI.Preferences.PreferencesPage[] { appearance, subtitles })
                {
                    var fallback = page.GetContextHelp(null);
                    var helpTexts = new HashSet<string>();
                    foreach (var control in page.Window.GetChildren().OfType<Window>().Where(child => child is
                        TextCtrl or Choice or CheckBox or Button or SpinCtrl))
                    {
                        var help = page.GetContextHelp(control);
                        Assert.AreNotEqual(fallback, help, $"Missing individual help for {control.Name}.");
                        Assert.IsTrue(helpTexts.Add(help), $"Repeated help for {control.Name}.");
                    }
                    Assert.IsTrue(helpTexts.Count > 0);
                }
                var background = subtitles.Window.GetChildren().OfType<TextCtrl>()
                    .Single(control => control.Name == "Background color");
                Assert.IsTrue(background.Enabled, "Shadow color must remain editable without a background box.");
                Assert.IsNull(appearance.Validate());
                Assert.IsNull(subtitles.Validate());
                subtitles.Apply();
                Assert.AreEqual(1.65, subtitleSettings.OutlineSize, .001, "Opening preferences rounded the saved outline size.");
                settings.ShowStatusBar = true;
                main.ApplyAppearance(settings);
                foreach (var child in frame.StatusBar.GetChildren()) child?.Update();
                StringAssert.Contains(frame.StatusBar.GetText(2), "00:30");
                main.ApplyAppearance(new AppearanceSettings());
                using var restoredToolbarFont = frame.ToolBar.Font;
                Assert.AreEqual(originalToolbarFont.FaceName, restoredToolbarFont.FaceName);
                Assert.AreEqual(originalToolbarFont.PointSize, restoredToolbarFont.PointSize);
                Assert.IsTrue(frame.ToolBar.IsShownOnScreen);
                Assert.IsTrue(frame.StatusBar.IsShownOnScreen);
                main.SetFullScreen(true);
                Assert.IsFalse(frame.ToolBar.IsShownOnScreen);
                Assert.IsFalse(frame.StatusBar.IsShownOnScreen);
                main.ApplyAppearance(new AppearanceSettings());
                Assert.IsFalse(frame.ToolBar.IsShownOnScreen, "Preferences exposed the toolbar in full-screen mode.");
                Assert.IsFalse(frame.StatusBar.IsShownOnScreen, "Preferences exposed the status bar in full-screen mode.");
                main.SetFullScreen(false);
                Assert.IsTrue(frame.ToolBar.IsShownOnScreen);
                Assert.IsTrue(frame.StatusBar.IsShownOnScreen);
            }
            catch (Exception error) { failure = error; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    [TestMethod, TestCategory("Integration")]
    public async Task SubtitlePreferencesApplyWithoutSelectingATrackOrOverridingEmbeddedStyles()
    {
        using var engine = NativeHost.Create();
        var mpv = NativeHost.Handle(engine);
        var defaults = new SubtitleSettings();
        Assert.AreEqual(defaults.FontSize, Convert.ToDouble(mpv.GetProperty("sub-font-size")), .01);
        Assert.AreEqual(defaults.OutlineSize, Convert.ToDouble(mpv.GetProperty("sub-border-size")), .01);
        var settings = new SubtitleSettings { Font = "Arial", FontSize = 44, Bold = true,
            TextColor = "#FFEEDD", ShowBackground = true, OutlineSize = 2, ShadowOffset = 4, Position = 80 };
        engine.ConfigureSubtitles(settings);
        await NativeHost.Flush(engine);
        Assert.AreEqual(44d, Convert.ToDouble(mpv.GetProperty("sub-font-size")), .01);
        Assert.AreEqual(80d, Convert.ToDouble(mpv.GetProperty("sub-pos")), .01);
        Assert.AreEqual("background-box", Convert.ToString(mpv.GetProperty("sub-border-style")));
        Assert.AreEqual(false, mpv.GetProperty("sub-ass-override"));
        Assert.AreEqual(false, mpv.GetProperty("sid"));
        engine.ConfigureVideoScaling(VideoScaling.Fill);
        await NativeHost.Flush(engine);
        Assert.AreEqual(1d, Convert.ToDouble(mpv.GetProperty("panscan")), .01);
        engine.ConfigureVideoScaling(VideoScaling.Stretch);
        await NativeHost.Flush(engine);
        Assert.AreEqual(false, mpv.GetProperty("keepaspect"));
        engine.ConfigureVideoScaling(VideoScaling.Fit);
        await NativeHost.Flush(engine);
        Assert.AreEqual(true, mpv.GetProperty("keepaspect"));
        Assert.AreEqual(0d, Convert.ToDouble(mpv.GetProperty("panscan")), .01);
    }
}
