using Avalonia.Controls;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private ServerReportView? _serverReport;
    private GridLength _serverReportWidth = new(1120);
    private GridLength? _previousReportDrawerWidth;
    private bool _restoreReportSidebar;

    private void OpenServerReport(InstanceProfile profile)
    {
        var view = new ServerReportView(profile, ServiceLocator.GetRequiredService<IServerReportService>(),
            _localization.CurrentCulture.TwoLetterISOLanguageName == "zh");
        OpenAdministrationDrawer(L("服务器报告", "Server report") + " · " + profile.Name, view);
        _serverReport = view;
        _restoreReportSidebar = !_sidebarCollapsed;
        SetSidebarCollapsed(true);
        _previousReportDrawerWidth = AdministrationDrawer.DrawerWidth;
        AdministrationDrawer.DrawerWidth = _serverReportWidth;
    }

    private void CloseServerReport()
    {
        _serverReport?.Close();
        _serverReport = null;
        if (_previousReportDrawerWidth is { } width)
        {
            _serverReportWidth = AdministrationDrawer.DrawerWidth;
            AdministrationDrawer.DrawerWidth = width;
            _previousReportDrawerWidth = null;
        }
        if (_restoreReportSidebar) SetSidebarCollapsed(false);
        _restoreReportSidebar = false;
    }
}
