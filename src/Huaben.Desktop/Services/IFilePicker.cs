using System.Threading.Tasks;

namespace Huaben.Desktop.Services;

public interface IFilePicker
{
    /// <summary>
    /// 打开文件夹选择对话框
    /// </summary>
    /// <param name="title">对话框标题</param>
    /// <returns>选择的文件夹路径，如果取消则返回 null</returns>
    Task<string?> PickFolderAsync(string title);

    /// <summary>
    /// 打开项目数据库文件选择对话框
    /// </summary>
    /// <returns>选择的项目数据库文件路径，如果取消则返回 null</returns>
    Task<string?> PickProjectDatabaseAsync();
    
    /// <summary>
    /// 打开新建项目数据库文件选择对话框
    /// </summary>
    /// <returns>选择的新建项目数据库文件路径，如果取消则返回 null</returns>
    Task<string?> PickNewProjectDatabaseAsync();
}
