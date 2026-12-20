using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Huaben.Desktop.Services;

public sealed class AvaloniaFilePicker : IFilePicker
{
    private readonly TopLevel? _topLevel;
    
    /// <summary>
    /// 仅供设计器预览使用。
    /// </summary>
    public AvaloniaFilePicker() { }

    public AvaloniaFilePicker(TopLevel topLevel)
    {
        _topLevel = topLevel;
    }

    /// <inheritdoc/>
    public async Task<string?> PickFolderAsync(string title)
    {
        if (_topLevel is null) return null;
        
        FolderPickerOpenOptions options = new()
        {
            Title = title,
            AllowMultiple = false
        };

        IReadOnlyList<IStorageFolder> folders = await _topLevel.StorageProvider.OpenFolderPickerAsync(options);

        if (folders.Count == 0) return null;

        return folders[0].TryGetLocalPath();
    }

    /// <inheritdoc/>
    public async Task<string?> PickProjectDatabaseAsync()
    {
        if (_topLevel is null) return null;
        
        FilePickerFileType databaseFiles = new("SQLite 数据库")
        {
            Patterns =
            [
                "*.sqlite",
                "*.sqlite3",
                "*.db",
                "*.db3"
            ]
        };

        FilePickerOpenOptions options = new()
        {
            Title = "打开项目数据库",
            AllowMultiple = false,
            FileTypeFilter = [databaseFiles]
        };

        IReadOnlyList<IStorageFile> files = await _topLevel.StorageProvider.OpenFilePickerAsync(options);

        if (files.Count == 0) return null;

        return files[0].TryGetLocalPath();
    }
    
    /// <inheritdoc/>
    public async Task<string?> PickNewProjectDatabaseAsync()
    {
        if (_topLevel is null) return null;

        FilePickerFileType databaseFiles = new("SQLite 数据库")
        {
            Patterns =
            [
                "*.sqlite",
                "*.sqlite3",
                "*.db",
                "*.db3"
            ]
        };

        FilePickerSaveOptions options = new()
        {
            Title = "新建项目数据库",
            SuggestedFileName = "narrative_editor.sqlite",
            DefaultExtension = "sqlite",
            FileTypeChoices = [databaseFiles],
            ShowOverwritePrompt = true
        };

        IStorageFile? file = await _topLevel.StorageProvider.SaveFilePickerAsync(options);

        return file?.TryGetLocalPath();
    }
}
