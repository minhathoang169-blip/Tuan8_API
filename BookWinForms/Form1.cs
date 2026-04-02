using BookWinForms.Models;
using BookWinForms.Services;

namespace BookWinForms;

public partial class Form1 : Form
{
    private readonly BookApiClient _apiClient = new();
    private readonly BindingSource _bookBindingSource = new();

    private readonly TextBox txtSearchKeyword = new();
    private readonly ComboBox cboSearchCategory = new();
    private readonly Button btnSearch = new();
    private readonly Button btnReload = new();
    private readonly Label lblResultCount = new();
    private readonly Label lblApiUrl = new();

    private readonly DataGridView dgvBooks = new();

    private readonly TextBox txtTitle = new();
    private readonly TextBox txtAuthor = new();
    private readonly NumericUpDown nudPrice = new();
    private readonly NumericUpDown nudQuantity = new();
    private readonly TextBox txtPublishedYear = new();
    private readonly ComboBox cboAddCategory = new();
    private readonly TextBox txtDescription = new();
    private readonly TextBox txtImagePath = new();
    private readonly Button btnBrowseImage = new();
    private readonly Button btnAddBook = new();
    private readonly Button btnClearForm = new();
    private readonly OpenFileDialog openFileDialogImage = new();

    public Form1()
    {
        InitializeComponent();
        BuildLayout();
        ConfigureBookGrid();
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await RunWithUiStateAsync(async () =>
        {
            await LoadCategoriesAsync();
            await LoadBooksAsync();
        });
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _apiClient.Dispose();
        base.OnFormClosed(e);
    }

    private void BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(16)
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 56F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 44F));

        lblApiUrl.AutoSize = true;
        lblApiUrl.Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
        lblApiUrl.ForeColor = Color.FromArgb(32, 64, 96);
        lblApiUrl.Text = "Windows Forms dang goi BookAPI tai http://localhost:9999";

        var searchPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0, 12, 0, 8)
        };

        searchPanel.Controls.Add(CreateSectionLabel("Tim kiem"));
        searchPanel.Controls.Add(CreateLabel("Tu khoa:"));

        txtSearchKeyword.Width = 220;
        txtSearchKeyword.PlaceholderText = "Nhap ten sach, tac gia...";
        txtSearchKeyword.KeyDown += async (_, eventArgs) =>
        {
            if (eventArgs.KeyCode != Keys.Enter)
            {
                return;
            }

            eventArgs.SuppressKeyPress = true;
            await RunWithUiStateAsync(LoadBooksAsync);
        };
        searchPanel.Controls.Add(txtSearchKeyword);

        searchPanel.Controls.Add(CreateLabel("The loai:"));
        cboSearchCategory.Width = 220;
        cboSearchCategory.DropDownStyle = ComboBoxStyle.DropDownList;
        searchPanel.Controls.Add(cboSearchCategory);

        btnSearch.Text = "Tim kiem";
        btnSearch.AutoSize = true;
        btnSearch.Click += async (_, _) => await RunWithUiStateAsync(LoadBooksAsync);
        searchPanel.Controls.Add(btnSearch);

        btnReload.Text = "Tai lai";
        btnReload.AutoSize = true;
        btnReload.Click += async (_, _) => await RunWithUiStateAsync(async () =>
        {
            txtSearchKeyword.Clear();
            await LoadCategoriesAsync();
            await LoadBooksAsync();
        });
        searchPanel.Controls.Add(btnReload);

        lblResultCount.AutoSize = true;
        lblResultCount.Padding = new Padding(16, 8, 0, 0);
        lblResultCount.Text = "Dang tai du lieu...";
        searchPanel.Controls.Add(lblResultCount);

        dgvBooks.Dock = DockStyle.Fill;
        dgvBooks.ReadOnly = true;
        dgvBooks.AllowUserToAddRows = false;
        dgvBooks.AllowUserToDeleteRows = false;
        dgvBooks.RowHeadersVisible = false;
        dgvBooks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        dgvBooks.MultiSelect = false;
        dgvBooks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvBooks.BackgroundColor = Color.White;
        dgvBooks.BorderStyle = BorderStyle.FixedSingle;
        dgvBooks.DataSource = _bookBindingSource;

        var addGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Them sach moi",
            Padding = new Padding(12)
        };

        var addLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 6
        };
        addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F));
        addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
        addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16F));
        addLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
        addLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        addLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        addLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        addLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        addLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        addLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        txtTitle.Dock = DockStyle.Fill;
        txtAuthor.Dock = DockStyle.Fill;
        txtPublishedYear.Dock = DockStyle.Fill;
        txtPublishedYear.PlaceholderText = "Vi du: 2024";

        cboAddCategory.Dock = DockStyle.Fill;
        cboAddCategory.DropDownStyle = ComboBoxStyle.DropDownList;

        nudPrice.Dock = DockStyle.Fill;
        nudPrice.Maximum = 1000000000;
        nudPrice.ThousandsSeparator = true;
        nudPrice.Increment = 5000;

        nudQuantity.Dock = DockStyle.Fill;
        nudQuantity.Maximum = 100000;
        nudQuantity.Minimum = 0;

        txtDescription.Dock = DockStyle.Fill;
        txtDescription.Multiline = true;
        txtDescription.ScrollBars = ScrollBars.Vertical;

        txtImagePath.Dock = DockStyle.Fill;
        txtImagePath.ReadOnly = true;

        btnBrowseImage.Text = "Chon anh";
        btnBrowseImage.AutoSize = true;
        btnBrowseImage.Click += (_, _) => BrowseImage();

        btnAddBook.Text = "Them sach";
        btnAddBook.AutoSize = true;
        btnAddBook.Click += async (_, _) => await RunWithUiStateAsync(AddBookAsync, "Them sach thanh cong.");

        btnClearForm.Text = "Lam moi form";
        btnClearForm.AutoSize = true;
        btnClearForm.Click += (_, _) => ClearAddForm();

        openFileDialogImage.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.webp";
        openFileDialogImage.Title = "Chon hinh anh sach";

        addLayout.Controls.Add(CreateLabel("Ten sach:"), 0, 0);
        addLayout.Controls.Add(txtTitle, 1, 0);
        addLayout.Controls.Add(CreateLabel("Tac gia:"), 2, 0);
        addLayout.Controls.Add(txtAuthor, 3, 0);

        addLayout.Controls.Add(CreateLabel("Gia:"), 0, 1);
        addLayout.Controls.Add(nudPrice, 1, 1);
        addLayout.Controls.Add(CreateLabel("So luong:"), 2, 1);
        addLayout.Controls.Add(nudQuantity, 3, 1);

        addLayout.Controls.Add(CreateLabel("Nam XB:"), 0, 2);
        addLayout.Controls.Add(txtPublishedYear, 1, 2);
        addLayout.Controls.Add(CreateLabel("The loai:"), 2, 2);
        addLayout.Controls.Add(cboAddCategory, 3, 2);

        addLayout.Controls.Add(CreateLabel("Anh sach:"), 0, 3);
        addLayout.Controls.Add(txtImagePath, 1, 3);
        addLayout.Controls.Add(btnBrowseImage, 2, 3);

        var imageHint = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Text = "Anh se duoc upload vao Content/ImageBooks cua API."
        };
        addLayout.Controls.Add(imageHint, 3, 3);

        addLayout.Controls.Add(CreateLabel("Mo ta:"), 0, 4);
        addLayout.Controls.Add(txtDescription, 1, 4);
        addLayout.SetColumnSpan(txtDescription, 3);

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight
        };
        actionPanel.Controls.Add(btnAddBook);
        actionPanel.Controls.Add(btnClearForm);
        addLayout.Controls.Add(actionPanel, 1, 5);
        addLayout.SetColumnSpan(actionPanel, 3);

        addGroup.Controls.Add(addLayout);

        root.Controls.Add(lblApiUrl, 0, 0);
        root.Controls.Add(searchPanel, 0, 1);
        root.Controls.Add(dgvBooks, 0, 2);
        root.Controls.Add(addGroup, 0, 3);

        Controls.Add(root);
        AcceptButton = btnSearch;
    }

    private void ConfigureBookGrid()
    {
        dgvBooks.AutoGenerateColumns = false;
        dgvBooks.Columns.Clear();

        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.Id),
            HeaderText = "ID",
            FillWeight = 35
        });
        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.Title),
            HeaderText = "Ten sach",
            FillWeight = 130
        });
        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.Author),
            HeaderText = "Tac gia",
            FillWeight = 100
        });
        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.CategoryName),
            HeaderText = "The loai",
            FillWeight = 80
        });

        var priceColumn = new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.Price),
            HeaderText = "Gia",
            FillWeight = 70,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" }
        };
        dgvBooks.Columns.Add(priceColumn);

        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.Quantity),
            HeaderText = "So luong",
            FillWeight = 55
        });
        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.PublishedYear),
            HeaderText = "Nam XB",
            FillWeight = 55
        });
        dgvBooks.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = nameof(BookItem.ImageUrl),
            HeaderText = "Duong dan anh",
            FillWeight = 150
        });
    }

    private async Task LoadCategoriesAsync()
    {
        var categories = await _apiClient.GetCategoriesAsync();
        BindCategoryComboBoxes(categories);
    }

    private void BindCategoryComboBoxes(IReadOnlyList<CategoryItem> categories)
    {
        var searchItems = new List<CategoryOption>
        {
            new() { Id = null, Name = "Tat ca the loai" }
        };
        searchItems.AddRange(categories.Select(category => new CategoryOption
        {
            Id = category.Id,
            Name = category.Name
        }));

        cboSearchCategory.DataSource = searchItems;
        cboSearchCategory.DisplayMember = nameof(CategoryOption.Name);
        cboSearchCategory.ValueMember = nameof(CategoryOption.Id);
        cboSearchCategory.SelectedIndex = 0;

        var addItems = categories.Select(category => new CategoryOption
        {
            Id = category.Id,
            Name = category.Name
        }).ToList();

        cboAddCategory.DataSource = addItems;
        cboAddCategory.DisplayMember = nameof(CategoryOption.Name);
        cboAddCategory.ValueMember = nameof(CategoryOption.Id);
        cboAddCategory.SelectedIndex = addItems.Count > 0 ? 0 : -1;

        UpdateActionAvailability(false);
    }

    private async Task LoadBooksAsync()
    {
        var selectedCategory = cboSearchCategory.SelectedItem as CategoryOption;
        var books = await _apiClient.SearchBooksAsync(txtSearchKeyword.Text, selectedCategory?.Id);

        _bookBindingSource.DataSource = books;
        lblResultCount.Text = $"Tim thay {books.Count} sach";
    }

    private async Task AddBookAsync()
    {
        var request = BuildCreateBookRequest();
        await _apiClient.CreateBookAsync(request);
        ClearAddForm();
        await LoadBooksAsync();
    }

    private CreateBookRequest BuildCreateBookRequest()
    {
        if (string.IsNullOrWhiteSpace(txtTitle.Text))
        {
            throw new InvalidOperationException("Ban chua nhap ten sach.");
        }

        if (string.IsNullOrWhiteSpace(txtAuthor.Text))
        {
            throw new InvalidOperationException("Ban chua nhap ten tac gia.");
        }

        var selectedCategory = cboAddCategory.SelectedItem as CategoryOption;
        if (selectedCategory?.Id is null)
        {
            throw new InvalidOperationException("Ban chua chon the loai.");
        }

        int? publishedYear = null;
        if (!string.IsNullOrWhiteSpace(txtPublishedYear.Text))
        {
            if (!int.TryParse(txtPublishedYear.Text.Trim(), out var parsedYear))
            {
                throw new InvalidOperationException("Nam xuat ban phai la so nguyen.");
            }

            publishedYear = parsedYear;
        }

        if (!string.IsNullOrWhiteSpace(txtImagePath.Text) && !File.Exists(txtImagePath.Text))
        {
            throw new InvalidOperationException("Khong tim thay file anh da chon.");
        }

        return new CreateBookRequest
        {
            Title = txtTitle.Text.Trim(),
            Author = txtAuthor.Text.Trim(),
            Price = nudPrice.Value,
            Quantity = decimal.ToInt32(nudQuantity.Value),
            PublishedYear = publishedYear,
            CategoryId = selectedCategory.Id.Value,
            Description = string.IsNullOrWhiteSpace(txtDescription.Text) ? null : txtDescription.Text.Trim(),
            ImageFilePath = string.IsNullOrWhiteSpace(txtImagePath.Text) ? null : txtImagePath.Text
        };
    }

    private void BrowseImage()
    {
        if (openFileDialogImage.ShowDialog(this) == DialogResult.OK)
        {
            txtImagePath.Text = openFileDialogImage.FileName;
        }
    }

    private void ClearAddForm()
    {
        txtTitle.Clear();
        txtAuthor.Clear();
        nudPrice.Value = 0;
        nudQuantity.Value = 0;
        txtPublishedYear.Clear();
        txtDescription.Clear();
        txtImagePath.Clear();
        if (cboAddCategory.Items.Count > 0)
        {
            cboAddCategory.SelectedIndex = 0;
        }
    }

    private async Task RunWithUiStateAsync(Func<Task> action, string? successMessage = null)
    {
        try
        {
            UpdateActionAvailability(true);
            await action();

            if (!string.IsNullOrWhiteSpace(successMessage))
            {
                MessageBox.Show(this, successMessage, "Thong bao", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Da co loi xay ra", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UpdateActionAvailability(false);
        }
    }

    private void UpdateActionAvailability(bool isBusy)
    {
        UseWaitCursor = isBusy;
        btnSearch.Enabled = !isBusy;
        btnReload.Enabled = !isBusy;
        btnBrowseImage.Enabled = !isBusy;
        btnClearForm.Enabled = !isBusy;
        btnAddBook.Enabled = !isBusy && cboAddCategory.Items.Count > 0;
        Cursor = isBusy ? Cursors.WaitCursor : Cursors.Default;
    }

    private static Label CreateLabel(string text)
    {
        return new Label
        {
            AutoSize = true,
            Text = text,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(0, 8, 0, 0)
        };
    }

    private static Label CreateSectionLabel(string text)
    {
        return new Label
        {
            AutoSize = true,
            Text = text,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point),
            Padding = new Padding(0, 7, 12, 0)
        };
    }

    private sealed class CategoryOption
    {
        public long? Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private void Form1_Load(object sender, EventArgs e)
    {

    }
}
