using SchoolLibrary.Application.Models;

namespace SchoolLibrary.UserInterface.Forms;

/// <summary>
/// Общ прозорец за въвеждане/редакция: полета „етикет – контрола“ и бутони „Запази“/„Отказ“.
/// При неуспешен запис показва съобщението от услугата и НЕ затваря прозореца,
/// за да може потребителят да поправи данните (FR-11, NFR-05).
/// </summary>
public abstract class EditDialogBase : Form
{
    private readonly TableLayoutPanel _fields;

    protected EditDialogBase(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        _fields = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 340));

        var saveButton = new Button { Text = "Запази", AutoSize = true };
        var cancelButton = new Button { Text = "Отказ", AutoSize = true, DialogResult = DialogResult.Cancel };
        saveButton.Click += (_, _) => OnSaveClicked();

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 8, 0, 0),
        };
        buttons.Controls.Add(cancelButton);
        buttons.Controls.Add(saveButton);

        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
        };
        root.Controls.Add(_fields);
        root.Controls.Add(buttons);
        Controls.Add(root);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    /// <summary>Съобщението от успешния запис – показва се от извикващия екран.</summary>
    public string SuccessMessage { get; private set; } = string.Empty;

    /// <summary>Изпълнява записа чрез съответната услуга.</summary>
    protected abstract OperationResult Save();

    protected T AddField<T>(string label, T control) where T : Control
    {
        control.Dock = DockStyle.Fill;
        _fields.Controls.Add(new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 6, 12, 3),
        });
        _fields.Controls.Add(control);
        return control;
    }

    /// <summary>Сив пояснителен текст под предходното поле.</summary>
    protected void AddHint(string text)
    {
        _fields.Controls.Add(new Label { AutoSize = true });
        _fields.Controls.Add(new Label
        {
            Text = text,
            AutoSize = true,
            MaximumSize = new Size(340, 0),
            ForeColor = SystemColors.GrayText,
        });
    }

    private void OnSaveClicked()
    {
        var result = Save();
        if (!result.Success)
        {
            MessageBox.Show(this, result.Message, "Данните не са записани", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        SuccessMessage = result.Message;
        DialogResult = DialogResult.OK;
    }
}
