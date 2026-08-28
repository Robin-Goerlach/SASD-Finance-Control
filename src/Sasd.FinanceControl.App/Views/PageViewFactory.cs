using Microsoft.Extensions.Logging;
using Sasd.FinanceControl.Application.Assets;
using Sasd.FinanceControl.Application.BankAccounts;
using Sasd.FinanceControl.Application.Banking;
using Sasd.FinanceControl.Application.Categories;
using Sasd.FinanceControl.Application.Documents;
using Sasd.FinanceControl.Application.Contracts;
using Sasd.FinanceControl.Application.Invoices;
using Sasd.FinanceControl.Application.Payments;
using Sasd.FinanceControl.Application.Orders;
using Sasd.FinanceControl.Application.Operations;
using Sasd.FinanceControl.Application.Reconciliation;
using Sasd.FinanceControl.Application.Reports;
using Sasd.FinanceControl.Application.Suppliers;
using Sasd.FinanceControl.App.Configuration;
using Sasd.FinanceControl.App.Presentation;
using Sasd.FinanceControl.App.Services;
using Sasd.FinanceControl.App.Views.Documents;
using Sasd.FinanceControl.App.Views.Contracts;
using Sasd.FinanceControl.App.Views.Assets;
using Sasd.FinanceControl.App.Views.Banking;
using Sasd.FinanceControl.App.Views.MasterData;
using Sasd.FinanceControl.App.Views.Payments;
using Sasd.FinanceControl.App.Views.Invoices;
using Sasd.FinanceControl.App.Views.Orders;
using Sasd.FinanceControl.App.Views.Reconciliation;
using Sasd.FinanceControl.App.Views.Reports;
using Sasd.FinanceControl.App.Views.Settings;

namespace Sasd.FinanceControl.App.Views;

/// <summary>Default factory for top-level WinForms views.</summary>
public sealed class PageViewFactory : IPageViewFactory
{
    private readonly AssetService _assetService;
    private readonly SupplierService _supplierService;
    private readonly CategoryService _categoryService;
    private readonly BankAccountService _bankAccountService;
    private readonly BankingService _bankingService;
    private readonly PaymentAssignmentService _paymentAssignmentService;
    private readonly ContractService _contractService;
    private readonly InvoiceService _invoiceService;
    private readonly IInvoiceLineFileImporter _invoiceLineImporter;
    private readonly PurchaseOrderService _purchaseOrderService;
    private readonly ReconciliationService _reconciliationService;
    private readonly ReportingService _reportingService;
    private readonly DocumentArchiveService _documentArchiveService;
    private readonly FinanceControlOptions _options;
    private readonly ApplicationPaths _paths;
    private readonly UserSettingsService _settingsService;
    private readonly IOperationalBackupService _backupService;
    private readonly IUserNotificationService _notifications;
    private readonly ILoggerFactory _loggerFactory;

    /// <summary>Initializes the factory and shared application services.</summary>
    public PageViewFactory(
        AssetService assetService,
        SupplierService supplierService,
        CategoryService categoryService,
        BankAccountService bankAccountService,
        BankingService bankingService,
        PaymentAssignmentService paymentAssignmentService,
        ContractService contractService,
        InvoiceService invoiceService,
        IInvoiceLineFileImporter invoiceLineImporter,
        PurchaseOrderService purchaseOrderService,
        ReconciliationService reconciliationService,
        ReportingService reportingService,
        DocumentArchiveService documentArchiveService,
        FinanceControlOptions options,
        ApplicationPaths paths,
        UserSettingsService settingsService,
        IOperationalBackupService backupService,
        IUserNotificationService notifications,
        ILoggerFactory loggerFactory)
    {
        _assetService = assetService;
        _supplierService = supplierService;
        _categoryService = categoryService;
        _bankAccountService = bankAccountService;
        _bankingService = bankingService;
        _paymentAssignmentService = paymentAssignmentService;
        _contractService = contractService;
        _invoiceService = invoiceService;
        _invoiceLineImporter = invoiceLineImporter;
        _purchaseOrderService = purchaseOrderService;
        _reconciliationService = reconciliationService;
        _reportingService = reportingService;
        _documentArchiveService = documentArchiveService;
        _options = options;
        _paths = paths;
        _settingsService = settingsService;
        _backupService = backupService;
        _notifications = notifications;
        _loggerFactory = loggerFactory;
    }

    /// <inheritdoc />
    public Control Create(PageDescriptor page, ShellStatus? shellStatus)
    {
        ArgumentNullException.ThrowIfNull(page);

        return page.Target switch
        {
            NavigationTarget.Dashboard => new DashboardView(page, shellStatus),
            NavigationTarget.Suppliers => new SupplierMasterDataView(
                _supplierService,
                _notifications,
                _loggerFactory.CreateLogger<SupplierMasterDataView>()),
            NavigationTarget.Categories => new CategoryMasterDataView(
                _categoryService,
                _notifications,
                _loggerFactory.CreateLogger<CategoryMasterDataView>()),
            NavigationTarget.Banking => new BankingView(
                _bankingService,
                _bankAccountService,
                _notifications,
                _loggerFactory.CreateLogger<BankingView>(),
                _loggerFactory),
            NavigationTarget.Payments => new PaymentAssignmentView(
                _paymentAssignmentService,
                _bankAccountService,
                _supplierService,
                _categoryService,
                _notifications,
                _loggerFactory.CreateLogger<PaymentAssignmentView>()),
            NavigationTarget.Reconciliation => new ReconciliationView(
                _reconciliationService,
                _notifications,
                _loggerFactory.CreateLogger<ReconciliationView>()),
            NavigationTarget.Contracts => new ContractManagementView(
                _contractService,
                _supplierService,
                _documentArchiveService,
                _notifications,
                _loggerFactory.CreateLogger<ContractManagementView>()),
            NavigationTarget.Invoices => new InvoiceManagementView(
                _invoiceService,
                _invoiceLineImporter,
                _reconciliationService,
                _supplierService,
                _documentArchiveService,
                _notifications,
                _loggerFactory.CreateLogger<InvoiceManagementView>()),
            NavigationTarget.Orders => new PurchaseOrderManagementView(
                _purchaseOrderService,
                _reconciliationService,
                _supplierService,
                _categoryService,
                _documentArchiveService,
                _notifications,
                _loggerFactory.CreateLogger<PurchaseOrderManagementView>()),
            NavigationTarget.Assets => new AssetManagementView(
                _assetService,
                _notifications,
                _loggerFactory.CreateLogger<AssetManagementView>()),
            NavigationTarget.Reports => new ReportsView(
                _reportingService,
                _notifications,
                _loggerFactory.CreateLogger<ReportsView>()),
            NavigationTarget.Documents => new DocumentArchiveView(
                _documentArchiveService,
                _supplierService,
                _notifications,
                _loggerFactory.CreateLogger<DocumentArchiveView>()),
            NavigationTarget.Settings => new SettingsView(
                _options,
                _paths,
                _settingsService,
                _backupService,
                _notifications,
                _loggerFactory.CreateLogger<SettingsView>()),
            _ => new PlaceholderView(page),
        };
    }
}
