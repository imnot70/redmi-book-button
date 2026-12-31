using System.Drawing;
using System.Windows.Forms;
using RedmiBookButton.App.UI;
using RedmiBookButton.Core.Input;

namespace RedmiBookButton.App.UI;

public sealed class KeyMappingEditorControl : UserControl
{
    private readonly FlowLayoutPanel _rows;
    private readonly Button _addButton;
    private readonly IReadOnlyList<KeyOption> _catalog;

    public KeyMappingEditorControl()
    {
        _catalog = KeyCatalog.GetAll();
        Dock = DockStyle.Fill;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _addButton = new Button
        {
            Text = "添加映射",
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };
        _addButton.Click += (_, _) => AddRow(null);

        _rows = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            AutoSize = false
        };

        root.Controls.Add(_addButton, 0, 0);
        root.Controls.Add(_rows, 0, 1);
        Controls.Add(root);
    }

    public void LoadMappings(IReadOnlyList<KeyMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);
        _rows.SuspendLayout();
        try
        {
            _rows.Controls.Clear();
            foreach (var mapping in mappings)
            {
                AddRow(mapping);
            }
        }
        finally
        {
            _rows.ResumeLayout(performLayout: true);
        }
    }

    public void SetReadOnly(bool readOnly)
    {
        _addButton.Enabled = !readOnly;
        foreach (var row in _rows.Controls.OfType<MappingRow>())
        {
            row.SetReadOnly(readOnly);
        }
    }

    public bool TryGetMappings(out IReadOnlyList<KeyMapping> mappings, out string? error)
    {
        var result = new List<KeyMapping>();
        var rowNumber = 0;
        foreach (var row in _rows.Controls.OfType<MappingRow>())
        {
            rowNumber++;
            if (!row.TryGetMapping(out var mapping))
            {
                mappings = Array.Empty<KeyMapping>();
                error = $"第 {rowNumber} 行还未完整选择来源键和目标键。";
                return false;
            }

            result.Add(mapping!);
        }

        mappings = result;
        error = null;
        return true;
    }

    private void AddRow(KeyMapping? mapping)
    {
        var row = new MappingRow(_catalog, mapping, RemoveRow)
        {
            Width = Math.Max(520, _rows.ClientSize.Width - 28),
            Margin = new Padding(0, 0, 0, 6)
        };
        _rows.Controls.Add(row);
    }

    private void RemoveRow(MappingRow row)
    {
        _rows.Controls.Remove(row);
        row.Dispose();
    }

    private sealed class MappingRow : UserControl
    {
        private readonly ComboBox _from;
        private readonly ComboBox _to;
        private readonly Button _remove;
        private readonly Action<MappingRow> _removeRow;

        public MappingRow(IReadOnlyList<KeyOption> catalog, KeyMapping? mapping, Action<MappingRow> removeRow)
        {
            _removeRow = removeRow;
            Height = 32;
            AutoSize = false;

            _from = CreateKeyPicker(catalog, mapping?.From);
            _to = CreateKeyPicker(catalog, mapping?.To);
            _remove = new Button
            {
                Text = "删除",
                Width = 54,
                Height = 28,
                Margin = new Padding(6, 0, 0, 0)
            };
            _remove.Click += (_, _) => _removeRow(this);

            var layout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = false
            };
            layout.Controls.Add(_from);
            layout.Controls.Add(new Label
            {
                Text = "→",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 28,
                Height = 28,
                Margin = new Padding(4, 0, 4, 0)
            });
            layout.Controls.Add(_to);
            layout.Controls.Add(_remove);
            Controls.Add(layout);
        }

        public void SetReadOnly(bool readOnly)
        {
            _from.Enabled = !readOnly;
            _to.Enabled = !readOnly;
            _remove.Enabled = !readOnly;
        }

        public bool TryGetMapping(out KeyMapping? mapping)
        {
            if (_from.SelectedItem is not KeyOption from || _to.SelectedItem is not KeyOption to)
            {
                mapping = null;
                return false;
            }

            mapping = new KeyMapping(from.Key, to.Key);
            return true;
        }

        private static ComboBox CreateKeyPicker(IReadOnlyList<KeyOption> catalog, KeyStroke? selected)
        {
            var options = catalog.ToList();
            KeyOption? selectedOption = null;
            if (selected is not null)
            {
                selectedOption = KeyCatalog.Find(selected.Value);
                if (selectedOption is null)
                {
                    selectedOption = new KeyOption(
                        $"未知 VK 0x{selected.Value.VirtualKey:X2} / Scan 0x{selected.Value.ScanCode:X2}",
                        selected.Value);
                    options.Add(selectedOption);
                }
            }

            var picker = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 220,
                Height = 28,
                DisplayMember = nameof(KeyOption.Name)
            };
            picker.Items.AddRange(options.Cast<object>().ToArray());
            if (selectedOption is not null)
            {
                picker.SelectedItem = selectedOption;
            }

            return picker;
        }
    }
}
