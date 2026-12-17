using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Management;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Security.Principal;
using System.Text.RegularExpressions;

class Doctor : Form {
    bool ru=true, busy;
    readonly TabControl tabs=new TabControl {Dock=DockStyle.Fill};
    readonly ListView devices=Grid(), updates=Grid();
    readonly FlowLayoutPanel bar=new FlowLayoutPanel {Dock=DockStyle.Top,Height=100,Padding=new Padding(6),AutoSize=true};
    readonly Label status=new Label {Dock=DockStyle.Bottom,Height=58,Padding=new Padding(10),AutoEllipsis=true};
    readonly DataGridView offers=new DataGridView {Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,RowHeadersVisible=false,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,BackgroundColor=Color.White,SelectionMode=DataGridViewSelectionMode.FullRowSelect};
    readonly CheckBox auto=new CheckBox {AutoSize=true,Margin=new Padding(10,14,4,4)};
    readonly Button[] buttons=new Button[7];
    static ListView Grid(){return new ListView {Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,ShowItemToolTips=true};}
    string T(string r,string e){return ru?r:e;}
    static bool Admin(){return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);}
    static string Flat(string s){return Regex.Replace(s??"", @"[\r\n\t]+"," ");}
    Doctor(){
        Text="Driver Doctor   /   0.3 preview"; Width=1140;Height=700; MinimumSize=new Size(780,520);
        Font=new Font("Segoe UI",10); BackColor=Color.FromArgb(237,243,248);
        var title=new Label {Dock=DockStyle.Top,Height=64,Text="   DRIVER DOCTOR     /     Windows   +   Windows Update",Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=Color.White,BackColor=Color.FromArgb(16,43,64),TextAlign=ContentAlignment.MiddleLeft};
        tabs.TabPages.Add("");foreach(var g in new[]{devices,updates}){tabs.TabPages.Add("");tabs.TabPages[tabs.TabCount-1].Controls.Add(g);}
        Controls.Add(tabs);Controls.Add(status);Controls.Add(bar);Controls.Add(title);
        Action[] actions={Inventory,Scan,Scan,Export,Report,Sources,delegate{ru=!ru;Labels();}};
        for(int i=0;i<actions.Length;i++){
            int j=i;
            var b=new Button {AutoSize=true,Height=39,FlatStyle=FlatStyle.Flat,BackColor=i==0?Color.Teal:Color.White,ForeColor=i==0?Color.White:Color.Black,Padding=new Padding(5,2,5,2)};
            b.FlatAppearance.BorderSize=0;b.Click+=delegate{try{actions[j]();}catch(Exception ex){status.Text=ex.Message;}};
            buttons[i]=b;bar.Controls.Add(b);
        }
        buttons[2].Visible=false;bar.Controls.Add(auto);
        tabs.TabPages[0].Controls.Add(offers);tabs.SelectedIndex=0;
        offers.Columns.Add(new DataGridViewButtonColumn {Width=135});
        foreach(int w in new[]{285,165,165,145,130})offers.Columns.Add(new DataGridViewTextBoxColumn {Width=w});
        offers.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
        offers.CellContentClick+=(o,e)=>{if(!busy && e.RowIndex>=0 && e.ColumnIndex==0)try{InstallRow(offers.Rows[e.RowIndex]);}catch(Exception ex){status.Text=ex.Message;}};
        Labels();FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy)e.Cancel=true;};
    }
    void Labels(){
        var names=T("Диагностика|Искать обновления|Установить выбранное|Экспорт драйверов|Отчёт|Производители|English","Inventory|Check updates|Install selected|Export drivers|Report|Vendors|Русский").Split('|');
        for(int i=0;i<7;i++)buttons[i].Text=names[i];
        tabs.TabPages[0].Text=T("Доступные обновления","Available updates");tabs.TabPages[1].Text=T("Все устройства","All devices");tabs.TabPages[2].Text=T("Проверка предложений","Offer details");
        auto.Text=T("Автоматически установить после скачивания","Install automatically after download");
        var fields=T("Действие|Устройство|Установлено|Предложено|Дата INF|Источник","Action|Device|Installed|Offered|INF date|Source").Split('|');
        for(int j=0;j<fields.Length;j++)offers.Columns[j].HeaderText=fields[j];
        foreach(DataGridViewRow row in offers.Rows)row.Cells[0].Value=T("Обновить","Update");
        Headers(devices,T("Код PnP|Устройство|Версия|Поставщик|Класс|Hardware ID","PnP code|Device|Version|Provider|Class|Hardware ID"),new[]{90,310,150,180,120,450});
        Headers(updates,T("Доступ|Предложение Windows Update|Дата INF|Класс|Hardware ID","Access|Windows Update offer|INF date|Class|Hardware ID"),new[]{320,460,135,120,400});
        status.Text=Admin()?T("Режим администратора","Administrator mode"):T("Для установки и экспорта запустите EXE от имени администратора.","Run the EXE as administrator to install or export drivers.");
    }
    static void Headers(ListView v,string s,int[] sizes){
        var a=s.Split('|');for(int i=0;i<a.Length;i++){if(v.Columns.Count<=i)v.Columns.Add(a[i],sizes[i]);else v.Columns[i].Text=a[i];}
    }
    void Work(string label,Func<string> job){
        busy=true;offers.Enabled=false;bar.Enabled=false;status.Text=label;
        var thread=new Thread(delegate(){
            string result;
            try{result=job();}catch(Exception e){result=String.Format("0x{0:X8}  {1}",e.HResult,e.Message);}
            Invoke((Action)delegate{status.Text=result;bar.Enabled=true;busy=false;offers.Enabled=true;});
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();
    }
    void Inventory(){
        devices.Items.Clear();tabs.SelectedIndex=1;
        Work(T("Чтение устройств…","Reading devices…"),delegate{
            var drivers=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
            using(var q=new ManagementObjectSearcher("SELECT DeviceID,DriverVersion,DriverProviderName FROM Win32_PnPSignedDriver"))
                foreach(ManagementObject x in q.Get())using(x)drivers[""+x["DeviceID"]]=new[]{""+x["DriverVersion"],""+x["DriverProviderName"]};
            var rows=new List<ListViewItem>();int errors=0;
            using(var q=new ManagementObjectSearcher("SELECT Name,DeviceID,PNPClass,HardwareID,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE Present=True"))
                foreach(ManagementObject x in q.Get())using(x){
                    string[] info;if(!drivers.TryGetValue(""+x["DeviceID"],out info))info=new[]{"",""};
                    string code=""+x["ConfigManagerErrorCode"];
                    var row=new ListViewItem(new[]{code,""+x["Name"],info[0],info[1],""+x["PNPClass"],String.Join(" | ",(x["HardwareID"] as string[])??new string[0])});
                    if(code!="" && code!="0"){row.ForeColor=Color.Firebrick;errors++;rows.Insert(0,row);}else rows.Add(row);
                }
            Invoke((Action)delegate{devices.Items.AddRange(rows.ToArray());});
            return T("Устройств: ","Devices: ")+rows.Count+T("   Ненулевой код PnP: ","   Nonzero PnP codes: ")+errors;
        });
    }
    static dynamic Session(){return Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.Session",true));}
    static dynamic Search(dynamic session){
        dynamic result=session.CreateUpdateSearcher().Search("IsInstalled=0 and IsHidden=0 and Type='Driver'");
        if((int)result.ResultCode!=2)throw new Exception("Windows Update: "+result.ResultCode);
        return result.Updates;
    }
    static bool Allowed(string cls,string name,string id){
        return Regex.IsMatch(cls,@"^(Display|Net|Bluetooth|MEDIA|Mouse|Keyboard|HIDClass|Camera|Image|Printer|AudioEndpoint)$",RegexOptions.IgnoreCase)
            && !String.IsNullOrWhiteSpace(id) && !Regex.IsMatch(name+" "+id,@"firmware|bios|uefi|прошив|микропрограм|\b(EC|VMD|RAID|RST|SCSI|NVMe|FW)\b",RegexOptions.IgnoreCase);
    }
    static string Key(dynamic u){return u.Identity.UpdateID+":"+u.Identity.RevisionNumber;}
    class Device {public string Name,Version,Provider,Class;}
    class Offer {public bool Interactive;public string Key,Name,Old,Next,Date,Title,Reason,Id,Class;}
    static Dictionary<string,List<Device>> Local(){
        var map=new Dictionary<string,List<Device>>(StringComparer.OrdinalIgnoreCase);
        var byDevice=new Dictionary<string,Device>(StringComparer.OrdinalIgnoreCase);
        using(var q=new ManagementObjectSearcher("SELECT DeviceID,DriverVersion,DriverProviderName,DeviceName FROM Win32_PnPSignedDriver"))
            foreach(ManagementObject x in q.Get())using(x)
                byDevice[""+x["DeviceID"]]=new Device{Name=""+x["DeviceName"],Version=""+x["DriverVersion"],Provider=""+x["DriverProviderName"]};
        using(var q=new ManagementObjectSearcher("SELECT DeviceID,HardwareID,PNPClass FROM Win32_PnPEntity WHERE Present=True"))
            foreach(ManagementObject x in q.Get())using(x){
                Device dev;if(!byDevice.TryGetValue(""+x["DeviceID"],out dev))continue;
                dev.Class=""+x["PNPClass"];
                foreach(string id in (x["HardwareID"] as string[]??new string[0]).Distinct(StringComparer.OrdinalIgnoreCase)){
                    if(!map.ContainsKey(id))map[id]=new List<Device>();
                    map[id].Add(dev);
                }
            }
        return map;
    }
    Offer Check(dynamic u, Dictionary<string,List<Device>> map){
        var a=new Offer{Key=Key(u),Title=""+u.Title,Class=""+u.DriverClass,Id=""+u.DriverHardwareID,Date=Convert.ToDateTime(u.DriverVerDate).ToString("yyyy-MM-dd")};
        a.Next=Regex.Match(a.Title,@"(?:^|\s)(\d+(?:\.\d+){1,3})\s*$").Groups[1].Value;
        List<Device> matches;
        Version current,next;
        if(Regex.IsMatch(a.Class+" "+a.Id,@"Firmware|UEFI|BIOS",RegexOptions.IgnoreCase))a.Reason=T("Прошивка заблокирована","Firmware blocked");
        else if(!map.TryGetValue(a.Id,out matches) || matches.Count!=1)a.Reason=T("Нет однозначного Hardware ID","No unique hardware match");
        else {
            Device dev=matches[0];a.Name=dev.Name;a.Old=dev.Version;
            a.Class+=" / "+dev.Class;
            if(!Allowed(dev.Class,a.Title,a.Id))a.Reason=T("Защищённый или неизвестный класс PnP","Protected or unknown PnP class");
            else if(!Version.TryParse(a.Old,out current)||!Version.TryParse(a.Next,out next))a.Reason=T("Нет сравнимой версии","Missing version");
            else if(String.IsNullOrWhiteSpace(dev.Provider)||!String.Equals(dev.Provider.Trim(),(""+u.DriverProvider).Trim(),StringComparison.OrdinalIgnoreCase))a.Reason=T("Другой поставщик","Provider mismatch");
            else if(next<=current)a.Reason=T("Та же версия или старее","Same or older version");
            else if(u.BundledUpdates!=null && u.BundledUpdates.Count>0)a.Reason=T("Составной пакет","Bundle");
            else a.Interactive=u.InstallationBehavior.CanRequestUserInput;
        }
        return a;
    }
    void Scan(){
        tabs.SelectedIndex=0;updates.Items.Clear();offers.Rows.Clear();
        Work(T("Поиск в Windows Update…","Checking Windows Update…"),delegate{
            dynamic list=Search(Session());var map=Local();var found=new List<Offer>();
            for(int i=0;i<list.Count;i++)found.Add(Check(list.Item(i),map));
            int count=0;
            Invoke((Action)delegate{
                foreach(var a in found){
                    updates.Items.Add(new ListViewItem(new[]{a.Reason??(a.Interactive?T("Нужен мастер установки","Interactive setup"):"OK"),a.Title,a.Date,a.Class,a.Id}));
                    if(a.Reason!=null)continue;
                    int n=offers.Rows.Add(T("Обновить","Update"),String.IsNullOrEmpty(a.Name)?a.Title:a.Name,a.Old,a.Next,a.Date,a.Interactive?T("Windows Update · мастер","Windows Update · interactive"):"Windows Update");
                    offers.Rows[n].Tag=a;count++;
                }
            });
            if(count==0 && found.Count>0)Invoke((Action)delegate{tabs.SelectedIndex=2;});
            return T("Доступно: ","Available: ")+count+" / "+found.Count+T(". Причины пропуска — «Проверка предложений».",". See Offer details for skipped packages.");
        });
    }
    string Folder(){
        if(!Admin())throw new Exception(T("Перезапустите программу от имени администратора.","Restart as administrator."));
        using(var dialog=new FolderBrowserDialog {Description=T("Куда сохранить драйверы?","Choose backup destination")}){
            if(dialog.ShowDialog()!=DialogResult.OK)return null;
            return Path.Combine(dialog.SelectedPath,"DriverDoctor-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        }
    }
    void Backup(string path){
        if(Directory.Exists(path))throw new IOException(path);
        Directory.CreateDirectory(path);
        var p=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"pnputil.exe"),"/export-driver * \""+path+"\""){UseShellExecute=false,CreateNoWindow=true};
        using(var proc=Process.Start(p)){proc.WaitForExit();if(proc.ExitCode!=0)throw new Exception("PnPUtil: "+proc.ExitCode);}
        if(!Directory.EnumerateFiles(path,"*.inf",SearchOption.AllDirectories).Any())throw new Exception("No INF: "+path);
    }
    void Export(){string path=Folder();if(path!=null)Work("PnPUtil…",delegate{Backup(path);return path;});}
    void InstallRow(DataGridViewRow row){
        Offer chosen=(Offer)row.Tag;
        bool automatic=auto.Checked && !chosen.Interactive;
        string path=Folder();if(path==null)return;
        if(MessageBox.Show(this,chosen.Title+"\n"+(chosen.Interactive?T("Возможен запрос мастера. Автоустановка отключена.\n","Setup may request input. Automatic install disabled.\n"):"")+chosen.Old+" → "+chosen.Next+"\n"+(automatic?T("Сохранить драйверы, скачать и установить?","Back up, download and install?"):T("Сохранить драйверы и скачать? Перед установкой спросим ещё раз.","Back up and download? Installation requires another confirmation.")),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
        offers.Rows.Clear();updates.Items.Clear();
        Work(T("Проверка, экспорт и установка…","Checking, exporting and installing…"),delegate{
            dynamic session=Session(), list=Search(session);
            for(int i=0;i<list.Count;i++){
                dynamic u=list.Item(i);
                if(Key(u)!=chosen.Key)continue;
                Offer fresh=Check(u,Local());
                if(fresh.Interactive!=chosen.Interactive || fresh.Reason!=null || fresh.Old!=chosen.Old || fresh.Id!=chosen.Id || fresh.Title!=chosen.Title)continue;
                if(!u.EulaAccepted){
                    bool yes=(bool)Invoke((Func<string,bool>)(license=>MessageBox.Show(this,license,T("Принять лицензию?","Accept license?"),MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes),(string)u.EulaText);
                    if(!yes)return T("Отменено","Canceled");u.AcceptEula();
                }
                Backup(path);
                dynamic collection=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl",true));
                collection.Add(u);
                dynamic download=session.CreateUpdateDownloader();download.Updates=collection;
                dynamic result=download.Download();
                if((int)result.ResultCode!=2 || !u.IsDownloaded)throw new Exception("Download: "+result.ResultCode+" / "+result.GetUpdateResult(0).HResult);
                if(!automatic && !(bool)Invoke((Func<bool>)(()=>MessageBox.Show(this,chosen.Title+"\n"+T("Установить сейчас?","Install now?"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)))return T("Скачано без установки.","Downloaded only.");
                dynamic installer=session.CreateUpdateInstaller();
                if(installer.RebootRequiredBeforeInstallation)return T("Сначала перезагрузите ПК.","Restart the PC first.");
                installer.Updates=collection; result=installer.Install();
                return T("Результат установки: ","Installation result: ")+result.ResultCode+" (2 = OK), HRESULT "+result.GetUpdateResult(0).HResult+
                    (result.RebootRequired?T(" · Нужна перезагрузка"," · Restart required"):"")+" · "+path;
            }
            return T("Предложение изменилось. Повторите поиск.","Offer changed. Scan again.");
        });
    }
    void Report(){
        using(var dlg=new SaveFileDialog{Filter="Text (*.txt)|*.txt",FileName="DriverDoctor.txt"}){
            if(dlg.ShowDialog()!=DialogResult.OK)return;
            using(var file=new StreamWriter(dlg.FileName,false,new UTF8Encoding(true))){
                file.WriteLine("Driver Doctor 0.3  "+DateTime.Now.ToString("s"));
                foreach(var v in new[]{devices,updates}){
                    file.WriteLine(String.Join("\t",v.Columns.Cast<ColumnHeader>().Select(c=>c.Text)));
                    foreach(ListViewItem row in v.Items)file.WriteLine(String.Join("\t",row.SubItems.Cast<ListViewItem.ListViewSubItem>().Select(c=>Flat(c.Text))));
                }
            }
            status.Text=dlg.FileName;
        }
    }
    void Sources(){
        var menu=new ContextMenuStrip();
        foreach(string url in new[]{"https://www.msi.com/support","https://www.nvidia.com/Download/index.aspx","https://www.intel.com/content/www/us/en/support/detect.html"}){
            string link=url;menu.Items.Add(new Uri(link).Host,null,delegate{Process.Start(new ProcessStartInfo(link){UseShellExecute=true});});
        }
        menu.Show(buttons[5],0,buttons[5].Height);
    }
    [STAThread] static int Main(string[] args){
        if(args.Contains("--test"))return Allowed("Net","Wi-Fi","PCI\\123") && !Allowed("Firmware","Update","x") && !Allowed("Display","BIOS update","x") && !Allowed("System","VMD","x") && !Allowed("Net","Driver","")?0:1;
        Application.EnableVisualStyles();
        if(args.Contains("--ui-test")){
            using(var app=new Doctor()){
                var map=new Dictionary<string,List<Device>>{{"PCI",new List<Device>{new Device{Name="demo",Version="1.0.0.1",Provider="demo",Class="HIDClass"}}}};
                var u=new {Identity=new {UpdateID="x",RevisionNumber=1},DriverClass="OtherHardware",Title="Demo - 1.0.0.2",DriverProvider="demo",DriverHardwareID="PCI",DriverVerDate=DateTime.Today,BundledUpdates=new {Count=0},InstallationBehavior=new {CanRequestUserInput=false}};
                if(app.Check(u,map).Reason!=null)return 2;
                map["PCI"][0].Class="System";if(app.Check(u,map).Reason==null)return 5;
                map["PCI"][0].Class="MEDIA";
                map["PCI"][0].Version="1.0.0.2";if(app.Check(u,map).Reason==null)return 3;
                map["PCI"][0].Version="2.0.0.0";if(app.Check(u,map).Reason==null)return 4;
                app.ru=false;app.Labels();app.ru=true;app.Labels();
                return app.devices.Columns.Count==6 && app.updates.Columns.Count==5 && app.tabs.TabCount==3 && app.offers.Columns.Count==6 ? 0:1;
            }
        }
        Application.Run(new Doctor());return 0;
    }
}
