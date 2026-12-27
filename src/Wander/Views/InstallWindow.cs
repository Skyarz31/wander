using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Wander.Core;
using Wander.Services;

namespace Wander.Views;

/// <summary>Shown at the first start of a downloaded Wander.exe: where it will be installed, which the user can change.</summary>
public static class InstallWindow
{
    /// <summary>True when Wander was installed elsewhere: the copy starts, and this one is closing.</summary>
    public static bool ShowIfNeeded(Window owner)
    {
        var s = AppSettings.Current;
        if (App.Secondary || App.StartedAtLogon || App.StartPath != null || Environment.ProcessPath is not { } exe) return false;
        if (!Installer.ShouldOffer(exe, s.InstalledAt, !s.SetupSeen, Known.Downloads, Path.GetTempPath())) return false;
        if (!Show(owner))
        {
            s.InstalledAt = exe;      // stays where it is: not asked again
            AppSettings.Notify(raise: false);
            return false;
        }
        if (Installer.Same(s.InstalledAt, exe)) return false;
        AppRestart.Quit();
        return true;
    }

    private static bool Show(Window owner)
    {
        var res = Application.Current.Resources;
        var w = Dialogs.Create(owner, Tr("Install Wander"), 560);
        var stack = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
        stack.Children.Add(new TextBlock { Text = Tr("Install Wander"), FontSize = 20, FontWeight = FontWeights.SemiBold });
        var intro = Dialogs.Muted(Tr("Wander is copied to this folder and added to the Start menu. You can then delete the file you downloaded."), 13.5);
        intro.Margin = new Thickness(0, 6, 0, 14);
        stack.Children.Add(intro);

        var folder = new TextBox { Text = Installer.DefaultFolder, VerticalContentAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(folder, Tr("Folder"));
        var browse = Dialogs.MakeButton(Tr("Browse…"), (Style)res["WanderButton"]);
        browse.Click += (_, _) => { if (FileDialogWindow.Ask(w, FileDialogMode.Folder, Tr("Select a folder")) is { } picked) folder.Text = Installer.FolderIn(picked); };
        var row = new DockPanel();
        DockPanel.SetDock(browse, Dock.Right);
        row.Children.Add(browse); row.Children.Add(folder);
        stack.Children.Add(row);

        var problem = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 10, 0, 0), Visibility = Visibility.Collapsed };
        problem.SetResourceReference(TextBlock.ForegroundProperty, "TDangerBrush");
        AutomationProperties.SetLiveSetting(problem, AutomationLiveSetting.Assertive);
        stack.Children.Add(problem);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };
        var later = Dialogs.MakeButton(Tr("Not now"), (Style)res["WanderButton"], isCancel: true);
        var go = Dialogs.MakeButton(Tr("Install"), (Style)res["AccentButton"], isDefault: true);
        bool installed = false;
        go.Click += (_, _) =>
        {
            string path = Environment.ExpandEnvironmentVariables(folder.Text.Trim().Trim('"'));
            try
            {
                if (!Path.IsPathFullyQualified(path)) throw new DirectoryNotFoundException(Tr("Cannot install here"));
                Installer.Install(path);
                installed = true;
                w.Close();
            }
            catch (Exception e) { problem.Text = Tr("Installation failed: {0}", e.Message); problem.Visibility = Visibility.Visible; }
        };
        buttons.Children.Add(later); buttons.Children.Add(go);
        stack.Children.Add(buttons);
        w.Content = stack;
        w.ShowDialog();
        return installed;
    }
}
