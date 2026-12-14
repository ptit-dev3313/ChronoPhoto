using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

namespace ChronoPhoto {
public class Photo {
 public string Source {get;set;}
 public string Target {get;set;}
 public string Name => Path.GetFileName(Source);
 public string NewName => Path.GetFileName(Target);
 public string State {get;set;}
 public string Date {get;set;}
 public string Detail {get;set;}
 public string Color => Detail!=null ? "#BB3434" : State=="Renommée" || State=="Restaurée" ? "#09745D" : "#526481";
 public bool Ready {get;set;}
 public long Size, Modified, Created;
 public bool Matches(string path) {
  var f=new FileInfo(path);
  return f.Exists && f.Length==Size && f.LastWriteTimeUtc.Ticks==Modified && f.CreationTimeUtc.Ticks==Created;
 }
 static DateTime? Shot(string file) {
  // Shell automation returns System.Photo.DateTaken as UTC with unspecified Kind.
  dynamic shell=null, folder=null, item=null;
  try {
   shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
   folder=shell.NameSpace(Path.GetDirectoryName(file));
   if(folder==null) return null;
   item=folder.ParseName(Path.GetFileName(file));
   if(item==null) return null;
   object value=item.ExtendedProperty("System.Photo.DateTaken");
   if(value is DateTime utc) return DateTime.SpecifyKind(utc,DateTimeKind.Utc).ToLocalTime();
   return null;
  } finally {
   foreach(object obj in new object[]{item,folder,shell})
    if(obj!=null) Marshal.ReleaseComObject(obj);
  }
 }
 public static List<Photo> Plan(string[] files) {
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var rows=new List<Photo>();
  foreach(var file in files.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)) {
   var row=new Photo{Source=file};
   rows.Add(row);
   try {
    var f=new FileInfo(file);
    row.Size=f.Length; row.Modified=f.LastWriteTimeUtc.Ticks; row.Created=f.CreationTimeUtc.Ticks;
    var taken=Shot(file);
    if(!taken.HasValue) {
     row.State="Sans date"; row.Target=file; row.Date="—";
     row.Detail="Date de prise de vue indisponible. Nom conservé."; continue;
    }
    var dt=taken.Value;
    row.Date=dt.ToString("dd/MM/yyyy HH:mm:ss",CultureInfo.InvariantCulture);
    var prefix="IMG_"+dt.ToString("yyyyMMdd_HHmmss",CultureInfo.InvariantCulture);
    var stem=Path.GetFileNameWithoutExtension(file);
    var tail=stem.Length>prefix.Length?stem.Substring(prefix.Length):"";
    if(stem==prefix || (stem.StartsWith(prefix+"_") && tail.Length>=3 && tail.Skip(1).All(char.IsDigit))) {
     row.Target=file; row.State="Déjà nommée"; continue;
    }
    int i=0;
    do {
     row.Target=Path.Combine(f.DirectoryName,prefix+(i==0?"":"_"+i.ToString("D2"))+f.Extension);
     i++;
    } while(File.Exists(row.Target)||Directory.Exists(row.Target)||!used.Add(row.Target));
    row.State="Prête";
    row.Ready=true;
   } catch(Exception e) {row.State="Inaccessible"; row.Detail=e.Message;}
  }
  return rows;
 }
 public bool Move(bool undo) {
  try {
   string from=undo?Target:Source, to=undo?Source:Target;
   if(!Matches(from)) throw new IOException("Le fichier a changé ou a été déplacé.");
   File.Move(from,to);
   Ready=false; State=undo?"Restaurée":"Renommée"; Detail=null;
   return true;
  } catch(Exception e) {State="Échec";Detail=e.Message;Ready=false;return false;}
 }
}
public partial class Main:Window {
 const string Pattern="*.jpg;*.jpeg;*.png;*.heic;*.heif;*.webp;*.tif;*.tiff;*.bmp;*.gif;*.avif;*.dng;*.cr2;*.cr3;*.nef;*.arw;*.raf;*.orf;*.rw2;*.jpe;*.jfif";
 List<Photo> rows=new List<Photo>(), history=new List<Photo>();
 bool busy;
 readonly Updates updates=new Updates();
 public Main(){
  InitializeComponent();
  ShowRows();
  Title="ChronoPhoto "+typeof(Main).Assembly.GetName().Version.ToString(3);
  Loaded+=async (s,e)=>await CheckUpdates(false);
  Closing+=(s,e)=>e.Cancel=busy;
 }
 async void CheckClicked(object sender,RoutedEventArgs e)=>await CheckUpdates(true);
 async Task CheckUpdates(bool manual) {
  if(!CheckButton.IsEnabled)return;
  bool installing=false;
  CheckButton.IsEnabled=false;
  UpdateStatus.Text="Recherche en cours…";
  try {
   var version=await updates.Check();
   if(!IsLoaded)return;
   if(version==null) {
    UpdateStatus.Text=manual?"À jour · vérifié à "+DateTime.Now.ToString("HH:mm:ss"):"À jour";
    return;
   }
   UpdateStatus.Text="Version "+version+" disponible";
   // Leave file dialogs and ongoing batches undisturbed.
   while(IsLoaded && (busy || !IsActive)) await Task.Delay(250);
   if(!IsLoaded || !ConfirmUpdate(version)) return;
   installing=true;
   busy=true;
   IsEnabled=false;
   UpdateStatus.Text="Téléchargement et vérification…";
   await updates.Install();
   busy=false;
   Close();
  } catch(Exception) {

   if(installing){busy=false;IsEnabled=true;}
   UpdateStatus.Text=installing?"Installation impossible":"Vérification indisponible";
   if(IsLoaded && (manual || installing))
    MessageBox.Show(this,"Impossible de terminer la mise à jour. Vérifie ta connexion et réessaie plus tard.","ChronoPhoto",MessageBoxButton.OK,MessageBoxImage.Warning);
  } finally {CheckButton.IsEnabled=true;}
 }
 bool ConfirmUpdate(Version version) {
  var content=new StackPanel{Margin=new Thickness(24)};
  var prompt=new Window{Title="Mise à jour de ChronoPhoto",Owner=this,ShowInTaskbar=false,
   WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,
   Width=472,SizeToContent=SizeToContent.Height,Background=Background,Content=content,FontSize=14};
  content.Children.Add(new TextBlock{Text="ChronoPhoto "+version+" est disponible",FontSize=21,FontWeight=FontWeights.SemiBold});
  content.Children.Add(new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,20),
   Text="L’application va télécharger la mise à jour et se fermer pour l’installer. Rouvre ChronoPhoto ensuite."+
    (history.Count>0?" Tu ne pourras plus annuler le dernier renommage après la fermeture.":"")});
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
  var later=new Button{Content="Plus tard",IsCancel=true,Style=(Style)FindResource(typeof(Button)),Margin=new Thickness(0,0,10,0)};
  var now=new Button{Content="Mettre à jour maintenant",Style=(Style)FindResource("primary")};
  later.Click+=(s,e)=>prompt.DialogResult=false;
  now.Click+=(s,e)=>prompt.DialogResult=true;
  buttons.Children.Add(later);
  buttons.Children.Add(now);
  content.Children.Add(buttons);
  return prompt.ShowDialog()==true;
 }
 void Resize(object s,SizeChangedEventArgs e) {
  var cols=((GridView)List.View).Columns;
  cols[0].Width=Math.Max(150,List.ActualWidth-570);
 }
 void ShowRows(string info=null) {
  List.ItemsSource=rows;List.Items.Refresh();
  bool empty=rows.Count==0;
  Empty.Visibility=empty?Visibility.Visible:Visibility.Collapsed;
  List.Visibility=empty?Visibility.Hidden:Visibility.Visible;
  Count.Text=empty?"":rows.Count+" photo"+(rows.Count>1?"s":"");
  Clear.IsEnabled=!empty;
  Undo.Visibility=history.Count>0?Visibility.Visible:Visibility.Collapsed;
  int n=rows.Count(r=>r.Ready);
  Apply.IsEnabled=n>0;
  Apply.Content=n>0?"Renommer ("+n+")":"Renommer";
  Info.Text=info??"Aucun écrasement. Les doublons reçoivent un suffixe _01, _02…";
 }
 async void LoadFiles(string[] paths) {
  if(busy)return;
  busy=true; IsEnabled=false;Info.Text="Lecture des dates…";
  try {

   rows=await Task.Run(()=>{
    var files=paths.SelectMany(p=>Directory.Exists(p)?Directory.GetFiles(p):new[]{p})
     .Where(p=>Pattern.Split(';').Contains("*"+Path.GetExtension(p),StringComparer.OrdinalIgnoreCase)).ToArray();
    return Photo.Plan(files);
   });
   ShowRows(rows.Count==0?"Aucune photo compatible dans la sélection.":null);
  } catch(Exception e){ShowRows(e.Message);}
  finally {busy=false;IsEnabled=true;}
 }
 void Pick(object s,RoutedEventArgs e) {
  var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="Photos|"+Pattern,Title="Sélectionner des photos"};
  if(d.ShowDialog(this)==true) LoadFiles(d.FileNames);
 }
 void Folder(object s,RoutedEventArgs e) {
  using(var d=new Forms.FolderBrowserDialog{Description="Choisis un dossier de photos (sans les sous-dossiers)",ShowNewFolderButton=false})
   if(d.ShowDialog()==Forms.DialogResult.OK)LoadFiles(new[]{d.SelectedPath});
 }
 void Dropped(object s,DragEventArgs e) {
  if(e.Data.GetData(DataFormats.FileDrop) is string[] paths)LoadFiles(paths);
 }

 void Reset(object s,RoutedEventArgs e){rows.Clear();ShowRows();}
 void Rename(object s,RoutedEventArgs e)=>Run(false);
 void Revert(object s,RoutedEventArgs e)=>Run(true);
 async void Run(bool undo) {
  var batch=undo?history:rows.Where(r=>r.Ready).ToList();
  var question=undo?"Restaurer les noms d’origine de ce lot ("+batch.Count+") ?":"Renommer les photos dans leur dossier ("+batch.Count+") ?";
  if(!undo && history.Count>0)question+="\nSeul ce nouveau lot pourra ensuite être annulé.";
  if(MessageBox.Show(this,question,"ChronoPhoto",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
  busy=true;IsEnabled=false;Info.Text="Renommage en cours…";
  List.ItemsSource=null;
  var done=await Task.Run(()=>batch.Where(r=>r.Move(undo)).ToList());
  if(undo) rows=batch;
  history=undo?batch.Except(done).ToList():done;
  busy=false;IsEnabled=true;
  ShowRows(done.Count+" / "+batch.Count+(undo?" restaurées.":" renommées.")+(batch.Count!=done.Count?" Survole « Échec » pour les détails.":""));
 }
}
}
