using Avalonia.Controls;
using LauncherGo.Domains.Models;
using Lucide.Avalonia;

namespace LauncherGo.Ui.Views;

public partial class LauncherMainWindow
{
    private DetailGrid ConfigFileTable(InstancePage page, IEnumerable<ModConfigurationFile> files, DetailLayout layout, Func<Task> refresh)
    {
        var table = (DetailGrid)CreateDetailTable(layout, (L("名称", "Name"), 134), (L("配置项", "Configuration file"), 184),
            (L("创建于", "Created"), 138), (L("修改于", "Modified"), 138), (L("目录", "Directory"), 184), (L("操作", "Actions"), 78));
        foreach (var file in files)
        {
            var edit = DetailButton(LucideIconKind.Pencil, L("编辑配置文件", "Edit configuration file"), async () =>
            {
                var editor = new ModConfigEditorWindow(file.FullPath, _localization.CurrentCulture.TwoLetterISOLanguageName == "zh");
                await editor.ShowDialog(this);
                if (editor.WasSaved) await refresh();
            });
            var delete = DeleteButton(L("删除配置文件", "Delete configuration file"), file.FullPath,
                () => ChangeFile(() => _mods.DeleteConfigurationFileAsync(page.Profile, file)));
            AddDetailRow(table, file.Owner?.Name ?? L("未识别模组", "Unidentified mod"), file.Name, file.Created, file.Modified,
                DirectoryCell(file.Directory, file.Directory), Actions(edit, delete));
        }
        if (table.Rows.Count == 0) AddTableMessage(table, L("暂无配置文件", "No configuration files"));
        return table;

        async Task ChangeFile(Func<Task> action)
        {
            if (page != _instancePage) return;
            var gate = InstanceGate(page.Profile);
            await gate.WaitAsync(page.Lifetime.Token);
            try { await action(); }
            finally { gate.Release(); }
            if (page == _instancePage) await refresh();
        }
    }

    private async Task RefreshConfigFiles(InstancePage page, ConfigForm form)
    {
        if (_configForm != form) return;
        var files = await _mods.GetConfigurationFilesAsync(page.Profile, page.Lifetime.Token);
        if (_configForm != form) return;
        form.Data.ModFiles.Clear();
        form.Data.ModFiles.AddRange(files);
        form.Filter(ConfigSearch.Text?.Trim() ?? "");
    }
}
