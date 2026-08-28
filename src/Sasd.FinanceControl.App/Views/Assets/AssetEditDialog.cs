using Sasd.FinanceControl.Application.Assets;
using Sasd.FinanceControl.Domain.Entities;

namespace Sasd.FinanceControl.App.Views.Assets;

/// <summary>Editor for one asset. Procurement provenance can only be selected while creating the asset.</summary>
public sealed class AssetEditDialog : Form
{
    private readonly TextBox _name=new(), _manufacturer=new(), _model=new(), _serial=new(), _tag=new(), _location=new(), _responsible=new(), _notes=new(){Multiline=true,Height=70};
    private readonly ComboBox _status=new(){DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly CheckBox _hasAcquisitionDate=new(){Text="Anschaffungsdatum"}, _hasValue=new(){Text="Netto-Anschaffungswert"}, _hasWarranty=new(){Text="Garantieende"};
    private readonly DateTimePicker _acquisitionDate=new(){Format=DateTimePickerFormat.Short}, _warranty=new(){Format=DateTimePickerFormat.Short};
    private readonly NumericUpDown _value=new(){DecimalPlaces=2,Maximum=1000000000M,ThousandsSeparator=true};
    private readonly Label _source=new(){AutoSize=true,MaximumSize=new Size(650,0)};
    private readonly AssetService _service; private Guid? _sourceId; private readonly AssetDetails? _existing;
    public CreateAssetRequest? CreateRequest { get; private set; } public UpdateAssetRequest? UpdateRequest { get; private set; }

    public AssetEditDialog(AssetService service, AssetDetails? existing=null)
    {
        _service=service; _existing=existing; Text=existing is null?"Asset anlegen":"Asset bearbeiten"; StartPosition=FormStartPosition.CenterParent; ClientSize=new Size(720,700); AutoScroll=true;
        foreach(var s in Enum.GetValues<AssetStatus>()) _status.Items.Add(new StatusOption(s,StatusText(s))); _status.SelectedIndex=0;
        var table=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Padding=new Padding(12)}; table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,190)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        Add(table,"Bezeichnung *",_name); Add(table,"Status",_status); Add(table,"Hersteller",_manufacturer); Add(table,"Modell",_model); Add(table,"Seriennummer",_serial); Add(table,"Inventarkennzeichen",_tag); Add(table,"Standort",_location); Add(table,"Verantwortlich",_responsible);
        Add(table,"",_hasAcquisitionDate); Add(table,"",_acquisitionDate); Add(table,"",_hasValue); Add(table,"",_value); Add(table,"",_hasWarranty); Add(table,"",_warranty);
        var sourcePanel=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill}; var choose=new Button{Text="Bestellposition wählen …",AutoSize=true}; choose.Click+=async(_,_)=>await ChooseSourceAsync(); sourcePanel.Controls.Add(choose); sourcePanel.Controls.Add(_source); Add(table,"Herkunft",sourcePanel); Add(table,"Notizen",_notes);
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(8)}; var save=new Button{Text="Speichern",AutoSize=true}; var cancel=new Button{Text="Abbrechen",AutoSize=true,DialogResult=DialogResult.Cancel}; save.Click+=(_,_)=>Save(); buttons.Controls.Add(save);buttons.Controls.Add(cancel);Controls.Add(table);Controls.Add(buttons);AcceptButton=save;CancelButton=cancel;
        if(existing is not null){ _name.Text=existing.Name; SelectStatus(existing.Status); _manufacturer.Text=existing.Manufacturer??"";_model.Text=existing.Model??"";_serial.Text=existing.SerialNumber??"";_tag.Text=existing.InventoryTag??"";_location.Text=existing.Location??"";_responsible.Text=existing.ResponsibleParty??"";_notes.Text=existing.Notes??""; SetDate(_hasAcquisitionDate,_acquisitionDate,existing.AcquisitionDate); if(existing.AcquisitionNetValue is decimal v){_hasValue.Checked=true;_value.Value=Math.Min(_value.Maximum,v);} SetDate(_hasWarranty,_warranty,existing.WarrantyEndDate); _sourceId=existing.SourcePurchaseOrderLineId; _source.Text=existing.Source is null?"Keine Bestellherkunft":$"{existing.Source.OrderNumber} – {existing.Source.ItemName}"; choose.Enabled=false; }
        else _source.Text="Keine Bestellherkunft (optional)";
    }
    private async Task ChooseSourceAsync(){ var candidates=await _service.SearchSourceCandidatesAsync(null); using var d=new PurchaseOrderAssetSourceDialog(candidates); if(d.ShowDialog(this)==DialogResult.OK){_sourceId=d.SelectedPurchaseOrderLineId; var c=candidates.First(x=>x.PurchaseOrderLineId==_sourceId); _source.Text=$"{c.OrderNumber} – {c.SupplierName} – {c.ItemName}";} }
    private void Save(){ try{ var status=((StatusOption)_status.SelectedItem!).Value; DateOnly? ad=_hasAcquisitionDate.Checked?DateOnly.FromDateTime(_acquisitionDate.Value):null; decimal? val=_hasValue.Checked?_value.Value:null; DateOnly? wd=_hasWarranty.Checked?DateOnly.FromDateTime(_warranty.Value):null; if(_existing is null) CreateRequest=new(_name.Text,status,_manufacturer.Text,_model.Text,_serial.Text,_tag.Text,_location.Text,_responsible.Text,ad,val,wd,_sourceId,_notes.Text); else UpdateRequest=new(_existing.Id,_name.Text,status,_manufacturer.Text,_model.Text,_serial.Text,_tag.Text,_location.Text,_responsible.Text,ad,val,wd,_notes.Text); DialogResult=DialogResult.OK;Close(); }catch(Exception ex){MessageBox.Show(this,ex.Message,"Asset",MessageBoxButtons.OK,MessageBoxIcon.Warning);} }
    private static void Add(TableLayoutPanel t,string label,Control c){var row=t.RowCount++;t.RowStyles.Add(new RowStyle(SizeType.AutoSize));t.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left,Margin=new Padding(3,8,3,3)},0,row);c.Dock=DockStyle.Fill;c.Margin=new Padding(3,4,3,4);t.Controls.Add(c,1,row);} private void SelectStatus(AssetStatus s){for(int i=0;i<_status.Items.Count;i++)if(((StatusOption)_status.Items[i]).Value==s){_status.SelectedIndex=i;break;}} private static void SetDate(CheckBox c,DateTimePicker p,DateOnly? v){if(v is DateOnly d){c.Checked=true;p.Value=d.ToDateTime(TimeOnly.MinValue);}} private sealed record StatusOption(AssetStatus Value,string Text){public override string ToString()=>Text;}
    internal static string StatusText(AssetStatus s)=>s switch{AssetStatus.Planned=>"Geplant",AssetStatus.InUse=>"Im Einsatz",AssetStatus.InStorage=>"Eingelagert",AssetStatus.Maintenance=>"Wartung",AssetStatus.Retired=>"Außer Betrieb",AssetStatus.Disposed=>"Entsorgt",AssetStatus.Lost=>"Verloren",_=>s.ToString()};
}
