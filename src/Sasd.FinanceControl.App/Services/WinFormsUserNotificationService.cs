namespace Sasd.FinanceControl.App.Services;

/// <summary>
/// WinForms implementation of user-facing notifications.
/// </summary>
public sealed class WinFormsUserNotificationService : IUserNotificationService
{
    /// <inheritdoc />
    public void ShowInformation(string title, string message)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    /// <inheritdoc />
    public void ShowError(string title, string message)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
