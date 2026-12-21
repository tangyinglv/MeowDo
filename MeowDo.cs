using System;
using System.IO;
using System.Windows.Media.Imaging;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
[assembly:System.Reflection.AssemblyTitle("喵记")]
[assembly:System.Reflection.AssemblyProduct("喵记")]
class PrivateBox:TextBox {protected override AutomationPeer OnCreateAutomationPeer(){return null;}}
public class Job {
 public List<string> pictures=new List<string>();
 public string group;
 public string title="",start="",end="",time="",kind="截止",done="",alert="";
 public List<int> checks=new List<int>();
}
class Cat:Window {
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MeowDo");
 static JavaScriptSerializer json=new JavaScriptSerializer(){MaxJsonLength=int.MaxValue};
 static string file(string name){return Path.Combine(root,name);}
 static string read(string n){return File.Exists(file(n))?File.ReadAllText(file(n)):"";}
 static void put(string n,string s){
 string f=file(n),t=f+".tmp"; File.WriteAllText(t,s);
 if(File.Exists(f))File.Replace(t,f,null);else File.Move(t,f);
 }
 static byte[] derive(string pw,byte[] salt){using(var k=new Rfc2898DeriveBytes(pw,salt,210000))return k.GetBytes(32);}
 static string sealDoc(string s,byte[] salt,byte[] key){return Convert.ToBase64String(salt.Concat(ProtectedData.Protect(Encoding.UTF8.GetBytes(s),key,DataProtectionScope.CurrentUser)).ToArray());}
 static string openDoc(byte[] b,byte[] key){return Encoding.UTF8.GetString(ProtectedData.Unprotect(b.Skip(16).ToArray(),key,DataProtectionScope.CurrentUser));}
 List<Job> jobs=new List<Job>();
 Window panel,viewer;
 StackPanel body,nav;
 TextBlock status,mark;
 TextBox note;
 byte[] key,salt;
 int page;
 bool editing,dirty;
 DateTime touch=DateTime.Now;
 string day=Today();
 static string Today(){return DateTime.Now.ToString("yyyy-MM-dd");}
 static Brush ink(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
 static TextBlock label(Panel p,string s,double size=14,string color="#294942"){
 var b=new TextBlock{Text=s,FontSize=size,Foreground=ink(color),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(5,5,5,5)};p.Children.Add(b);return b;}
 static Button btn(Panel p,string s,Action a,bool on=false){
 var b=new Button{Content=s,Background=ink(on?"#526E43":"#EAF2F6"),Foreground=ink(on?"White":"#36576C"),BorderThickness=new Thickness(0),Padding=new Thickness(10,6,10,6),Margin=new Thickness(3),Cursor=Cursors.Hand};
 b.Template=pill;b.FontSize=13;b.VerticalAlignment=VerticalAlignment.Center;b.Click+=(o,e)=>a();p.Children.Add(b);return b;}
 static StackPanel row(Panel p){var r=new StackPanel{Orientation=Orientation.Horizontal};p.Children.Add(r);return r;}
 static TextBox box(Panel p,string s,int h,bool priv=false){
 TextBox b=priv?new PrivateBox():new TextBox();b.Text=s;b.Height=h;b.AcceptsReturn=h>42;b.TextWrapping=TextWrapping.Wrap;b.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;b.Margin=new Thickness(4);b.Padding=new Thickness(7);b.BorderBrush=ink("#D6E3DC");b.Foreground=ink("#24443C");b.IsUndoEnabled=!priv;b.IsInactiveSelectionHighlightEnabled=false;SpellCheck.SetIsEnabled(b,false);p.Children.Add(b);return b;}
 static Window confirmation(Window owner,string title,string detail,string cancel,string action){
 var w=new Window{Owner=owner,Title=title,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,
 WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
 Topmost=true,Width=380,SizeToContent=SizeToContent.Height,FontFamily=new FontFamily("Microsoft YaHei UI"),UseLayoutRounding=true};
 var stack=new StackPanel();
 w.Content=new Border{Margin=new Thickness(16),Padding=new Thickness(20,19,20,18),Child=stack,CornerRadius=new CornerRadius(21),
 Background=ink("#FFFEFA"),BorderBrush=ink("#E5E9DD"),BorderThickness=new Thickness(1),
 Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=16,ShadowDepth=3,Opacity=.18}};
 var header=row(stack);
 header.Children.Add(new Border{Width=34,Height=34,CornerRadius=new CornerRadius(17),Background=ink("#EEF2E7"),Margin=new Thickness(3,0,7,0),
 Child=new TextBlock{Text=title.StartsWith("删除")?"\uE74D":"\uE70F",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=16,Foreground=ink("#526E43"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}});
 var h=label(header,title,17);h.FontWeight=FontWeights.SemiBold;h.VerticalAlignment=VerticalAlignment.Center;
 var info=label(stack,detail,13,"#596A63");info.Margin=new Thickness(5,12,5,18);info.LineHeight=22;info.MaxHeight=132;info.TextTrimming=TextTrimming.CharacterEllipsis;
 var actions=row(stack);actions.HorizontalAlignment=HorizontalAlignment.Right;
 var discard=btn(actions,action,()=>w.DialogResult=true);
 discard.Background=ink("#F9EDE7");discard.Foreground=ink("#974934");
 var keep=btn(actions,cancel,()=>w.DialogResult=false,true);
 foreach(var b in new[]{discard,keep}){b.MinWidth=102;b.Padding=new Thickness(15,9,15,9);}
 keep.IsCancel=true;w.ContentRendered+=delegate{keep.Focus();};
 return w;
 }
 bool confirm(string title,string detail,string cancel,string action){return confirmation(panel,title,detail,cancel,action).ShowDialog()==true;}
 bool discardChanges(){return confirm("放弃本次修改？","离开后，未保存的任务修改将丢失。","继续编辑","放弃修改");}
 string typeAt(int i){return sheets[i].Kind??(i==0?"任务":i==1?"分块":i==2?"密码":"笔记");}
 string kindNow {get{return typeAt(page);}}
 string scoped(int i,string name){return (i<3?"":"page-"+i+"-")+name;}
 string vaultFile(){return scoped(page,"vault.bin");}
 string blockFile(){return scoped(page,"ideas.json");}
 class TaskData{
 public List<Job> tasks=new List<Job>();
 public List<string> names=new List<string>{"贯穿","每日","截止"};
 public Dictionary<string,string> labels=new Dictionary<string,string>();}
 Dictionary<int,TaskData> allTasks=new Dictionary<int,TaskData>();
 TaskData loadTasks(int i){
 TaskData t;if(allTasks.TryGetValue(i,out t))return t;
 t=new TaskData();var f=scoped(i,"jobs.json");
 if(File.Exists(file(f)))t.tasks=json.Deserialize<List<Job>>(read(f));
 var g=scoped(i,"groups.json");if(File.Exists(file(g)))t.names=json.Deserialize<List<string>>(read(g));
 var c=scoped(i,"group-names.json");if(File.Exists(file(c)))t.labels=json.Deserialize<Dictionary<string,string>>(read(c));
 if(File.Exists(file(f))&&File.GetLastWriteTime(file(f)).Date<DateTime.Today){
 foreach(var job in t.tasks.Where(x=>x.kind=="每日"))job.checks.Clear();put(f,json.Serialize(t.tasks));}
 allTasks[i]=t;return t;}
 void save(){put(scoped(page,"jobs.json"),json.Serialize(jobs));}
 void selectTasks(){var t=loadTasks(page);jobs=t.tasks;groups=t.names;captions=t.labels;}
 public class DocumentParts{public string Text;public List<Idea> Cards;public List<string> Images;}
 const string marker="\u0001MeowDoBlocks1\n";
 string secret(){return mainPics.Count==0&&ideas.Count==0&&!note.Text.StartsWith(marker,StringComparison.Ordinal)?note.Text:marker+json.Serialize(new DocumentParts{Text=note.Text,Cards=ideas,Images=mainPics});}
 void openSecret(string s){
 ideas=new List<Idea>();
 if(s.StartsWith(marker,StringComparison.Ordinal)){var parts=json.Deserialize<DocumentParts>(s.Substring(marker.Length));ideas=parts.Cards;mainPics=parts.Images??new List<string>();s=parts.Text;}
 doc(s);}
 static bool done(Job j){return j.kind=="每日"?j.done.Split(',').Contains(Today()):j.done!="";}
 static string due(Job j){return (j.kind=="每日"?Today():j.end)+" "+j.time;}
 static bool active(Job j){return j.kind!="每日"||(String.CompareOrdinal(j.start,Today())<=0&&String.CompareOrdinal(j.end,Today())>=0);}
 List<string> groups=new List<string>{"贯穿","每日","截止"};
 Dictionary<string,string> captions=new Dictionary<string,string>();
 string caption(string id){return captions.ContainsKey(id)?captions[id]:id;}
 void saveNames(){put(scoped(page,"group-names.json"),json.Serialize(captions));}
 string category(Job j){var g=j.group??j.kind;return groups.Contains(g)?g:"未分组";}
 static ControlTemplate menuFrame=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ContextMenu'>
 <Border Margin='10,8,10,13' Background='#FFFEFA' BorderBrush='#DDE6D7' BorderThickness='1' CornerRadius='16' Padding='6' Width='158'>
 <Border.Effect><DropShadowEffect BlurRadius='12' ShadowDepth='3' Direction='270' Color='#253D32' Opacity='0.19'/></Border.Effect>
 <ItemsPresenter/></Border></ControlTemplate>");
 static ControlTemplate menuRow=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='MenuItem'>
 <Border BorderBrush='#E6EBDC' BorderThickness='{TemplateBinding BorderThickness}' Background='Transparent' Padding='{TemplateBinding Padding}'>
 <Border Name='bg' Background='Transparent' CornerRadius='10' Height='36'>
 <StackPanel Orientation='Horizontal' VerticalAlignment='Center' Margin='12,0,0,0'>
 <TextBlock FontFamily='Segoe MDL2 Assets' FontSize='15' Width='29' VerticalAlignment='Center' Foreground='{TemplateBinding Foreground}' Text='{TemplateBinding Tag}'/>
 <ContentPresenter ContentSource='Header' VerticalAlignment='Center'/>
 </StackPanel></Border></Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='bg' Property='Background' Value='{Binding Background, RelativeSource={RelativeSource TemplatedParent}}'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.42'/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate>");
 void menu(FrameworkElement target,string title,Action action,bool enabled=true){
 if(target.ContextMenu==null)target.ContextMenu=new ContextMenu{FontFamily=panel.FontFamily,FontSize=14,Background=Brushes.Transparent,Template=menuFrame,UseLayoutRounding=true,HasDropShadow=false};
 bool danger=title.StartsWith("删除"),split=danger&&target.ContextMenu.Items.Count>0;
 var item=new MenuItem{Header=title,IsEnabled=enabled,Template=menuRow,FocusVisualStyle=null,Cursor=Cursors.Hand,
 Foreground=ink(danger?"#A34D41":"#304E42"),Background=ink(danger?"#FAEDE7":"#E6F0DD"),
 Tag=title=="复制"?"\uE8C8":title=="粘贴"?"\uE77F":title=="剪切"?"\uE8C6":title=="全选"?"\uE8B3":danger?"\uE74D":title=="添加任务"?"\uE710":"\uE70F",
 Margin=new Thickness(0,split?4:0,0,0),Padding=new Thickness(0,split?4:0,0,0),BorderThickness=new Thickness(0,split?1:0,0,0)};
 item.Click+=delegate{action();};target.ContextMenu.Items.Add(item);}
 void removeTab(int x){
 if(visible().Count<=1||!flush())return;
 if(editing&&!managing&&!confirm("删除页签？","删除页签会同时放弃尚未保存的任务修改。","继续编辑","删除页签"))return;
 sheets[x].Hidden=true;persist(x==page?visible()[0]:page);
 status.Text="已删除页签，可在「管理」中恢复";}
 void changeGroup(string old,string name){
 if(old==null)groups.Add(name);
 else{
 foreach(var j in jobs.Where(j=>category(j)==old).ToList())j.group=name??"未分组";
 if(name==null){groups.Remove(old);captions.Remove(old);saveNames();}else groups[groups.IndexOf(old)]=name;
 save();}
 put(scoped(page,"groups.json"),json.Serialize(groups));show(page);}
 void removeGroup(string g){
 int n=jobs.Count(j=>category(j)==g);
 if(n>0&&!confirm("删除分组？",n+" 条任务将移至「"+caption("未分组")+"」，提醒和完成记录保留。将删除的分组为「"+caption(g)+"」。","取消","删除分组"))return;
 changeGroup(g,null);}
 void groupEditor(string old){
 editing=true;body.Children.Clear();scroll.ScrollToTop();
 label(body,old==null?"新建分组":"重命名分组",18);
 var input=box(body,old==null?"":caption(old),40);input.MaxLength=12;
 Action apply=delegate{string name=input.Text.Trim();
 if(name==""||groups.Concat(new[]{"未分组","完成"}).Any(id=>id!=old&&caption(id)==name)){status.Text="请输入不重复的分组名称";return;}
 if(old!=null){captions[old]=name;saveNames();show(page);}
 else{string id=name;if(groups.Contains(id)||id=="完成"||id=="未分组")id=Guid.NewGuid().ToString("N");
 captions[id]=name;saveNames();changeGroup(null,id);}};
 var r=row(body);btn(r,"保存",apply,true);btn(r,"取消",()=>show(page));
 input.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)apply();};input.Focus();input.SelectAll();}
 void addTo(string g){edit(new Job{group=g,kind=g=="每日"||g=="截止"?g:"贯穿"});}
 void deleteTask(Job j){if(confirm("删除这条任务？","任务及其完成记录将一起删除。","取消","删除任务")){jobs.Remove(j);save();show(page);}}
 static CheckBox taskLine(StackPanel card,string line,bool main,bool marked,Action click){
 var row=new DockPanel{Margin=new Thickness(0,4,0,4)};
 card.Children.Add(row);
 var check=new CheckBox{IsChecked=marked,Width=21,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,3,0,0)};
 row.Children.Add(check);
 var text=label(row,line.TrimStart(),main?14:13,main?"#294942":"#46615C");
 text.Margin=new Thickness(0);text.LineHeight=20;text.Cursor=Cursors.Hand;
 if(main)text.FontWeight=FontWeights.SemiBold;
 text.MouseLeftButtonUp+=delegate{if(!main)check.IsChecked=check.IsChecked!=true;click();};
 return check;}
 void tasks(){
 var bar=row(body);btn(bar,"＋ 新任务",()=>edit(new Job()),true);btn(bar,"＋ 分组",()=>groupEditor(null));btn(bar,"完成记录",history);
 label(body,DateTime.Now.ToString("M/d dddd")+"    ·    点击分组名改名，右键管理",13,"#51696E");
 foreach(string k in groups.Concat(new[]{"未分组","完成"})){
 var list=jobs.Where(j=>k=="完成"?done(j):category(j)==k&&!done(j)).OrderBy(j=>due(j).Trim()==""?"9999":due(j)).ToList();
 if(list.Count==0&&(k=="完成"||k=="未分组"))continue;
 var group=row(body);group.Margin=new Thickness(2,10,0,2);group.Children.Add(new Border{Background=ink(k=="贯穿"?"#7C9559":k=="每日"?"#DEB956":k=="截止"?"#779EBD":"#90AC7C"),Width=6,Height=17,CornerRadius=new CornerRadius(3)});var heading=label(group,caption(k)+"    "+list.Count,15);heading.FontWeight=FontWeights.SemiBold;heading.Cursor=Cursors.Hand;heading.ToolTip="点击改名";heading.MaxWidth=240;heading.MouseLeftButtonUp+=delegate{groupEditor(k);};
 if(k!="完成")menu(group,"添加任务",()=>addTo(k));
 menu(group,"重命名",()=>groupEditor(k));
 group.Background=Brushes.Transparent;
 if(k!="完成"){
 btn(group,"＋ 任务",()=>addTo(k));
 if(k!="未分组"){
 menu(group,"删除分组",()=>removeGroup(k));}}
 foreach(var j in list){
 var card=new StackPanel{Margin=new Thickness(10,8,10,8)};
 body.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(12),Child=card,Margin=new Thickness(2,3,2,4)});
 card.Background=Brushes.Transparent;menu(card,"编辑任务",()=>edit(j));menu(card,"删除任务",()=>deleteTask(j));
 var lines=j.title.Replace("\r","").Split('\n');
 var c=taskLine(card,lines[0],true,done(j),()=>edit(j));c.IsEnabled=active(j);
 c.Click+=delegate{if(done(j))j.done=String.Join(",",j.done.Split(',').Where(x=>x!=Today()&&j.kind=="每日"));else j.done=(j.done+","+Today()).Trim(',');save();show(page);};
 for(int i=1;i<lines.Length;i++){int n=i;if(lines[n].Trim()=="")continue;
 Action toggle=delegate{if(!j.checks.Remove(n))j.checks.Add(n);save();};
 var sub=taskLine(card,lines[n],false,j.checks.Contains(n),toggle);
 sub.Click+=delegate{toggle();};}
 if(j.pictures.Count>0){var galleryPanel=new StackPanel();card.Children.Add(galleryPanel);gallery(galleryPanel,j.pictures,null);}
 string info=(j.start==""?"":j.start+" 至 ")+j.end+" "+j.time;
 if(info.Trim()!="")label(card,info+(active(j)?"":"  · 非执行期"),12,"#837263").Margin=new Thickness(21,4,0,4);
 }}}
 void history(){editing=true;body.Children.Clear();btn(body,"‹ 返回",()=>show(page));
 foreach(var x in jobs.SelectMany(j=>j.done.Split(',').Where(s=>s!="").Select(s=>new{date=s,title=j.title})).OrderByDescending(x=>x.date))label(body,x.date+"   "+x.title);}
 Grid surface; Border shade;
 void dismiss(){if(shade!=null){surface.Children.Remove(shade);shade=null;}}
 StackPanel overlay(){
 dismiss();var p=new StackPanel{Width=294};
 var card=new Border{Background=ink("#FFFEF9"),CornerRadius=new CornerRadius(20),Padding=new Thickness(14),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Child=new ScrollViewer{Content=p,MaxHeight=panel.Height-62,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
 shade=new Border{Background=ink("#61344845"),CornerRadius=new CornerRadius(22),Child=card};
 shade.MouseLeftButtonDown+=(o,e)=>{if(e.OriginalSource==shade){dismiss();e.Handled=true;}};
 surface.Children.Add(shade);return p;}
 void calendar(string old,Action<string> picked){
 var p=overlay();DateTime chosen;
 if(!DateTime.TryParse(old,out chosen))chosen=DateTime.Today;
 var month=new DateTime(chosen.Year,chosen.Month,1);
 Action<DateTime> set=d=>{picked(d.ToString("yyyy-MM-dd"));dismiss();};
 Action draw=null;draw=delegate{
 p.Children.Clear();var n=row(p);btn(n,"‹",()=>{if(month.Year>1||month.Month>1)month=month.AddMonths(-1);draw();});
 var header=label(n,month.ToString("yyyy 年 M 月"),16);header.Width=207;header.TextAlignment=TextAlignment.Center;header.FontWeight=FontWeights.Bold;
 btn(n,"›",()=>{if(month.Year<9999||month.Month<12)month=month.AddMonths(1);draw();});
 var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=7};p.Children.Add(grid);
 foreach(char c in "一二三四五六日"){var t=label(grid,c.ToString(),12,"#638298");t.TextAlignment=TextAlignment.Center;}
 for(int i=0;i<((int)month.DayOfWeek+6)%7;i++)grid.Children.Add(new Border());
 for(int i=1;i<=DateTime.DaysInMonth(month.Year,month.Month);i++){
 var d=month.AddDays(i-1);var b=btn(grid,i.ToString(),()=>set(d),d==chosen&&old!="");b.Padding=new Thickness(0);b.Height=32;
 if(d!=chosen||old=="")b.Background=d==DateTime.Today?ink("#F9E6AC"):ink("#EFF4EF");
 }
 var foot=row(p);btn(foot,"今天",()=>set(DateTime.Today),true);btn(foot,"明天",()=>set(DateTime.Today.AddDays(1)));btn(foot,"清空",()=>{picked("");dismiss();});btn(foot,"取消",dismiss);
 };draw();}
 void clock(string old,Action<string> picked){
 var p=overlay();int hour=old==""?9:int.Parse(old.Substring(0,2));int minute=old==""?0:int.Parse(old.Substring(3,2));
 Action<bool> draw=null;draw=hours=>{
 p.Children.Clear();var r=row(p);
 btn(r,hour.ToString("00")+" 时",()=>draw(true),hours);btn(r,minute.ToString("00")+" 分",()=>draw(false),!hours);
 label(r,hours?"选择小时":"选择分钟",14);
 var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=hours?6:8};p.Children.Add(grid);
 for(int i=0;i<(hours?24:60);i++){int x=i;var b=btn(grid,x.ToString("00"),delegate{if(hours){hour=x;draw(false);}else{minute=x;draw(false);}},x==(hours?hour:minute));b.Padding=new Thickness(0);b.Height=31;b.Margin=new Thickness(2);}
 var foot=row(p);btn(foot,"确定",()=>{picked(hour.ToString("00")+":"+minute.ToString("00"));dismiss();},true);btn(foot,"不提醒",()=>{picked("");dismiss();});btn(foot,"取消",dismiss);
 };draw(true);}
 static StackPanel paper(Panel parent){
 var p=new StackPanel();parent.Children.Add(new Border{Background=ink("#FFFEFA"),CornerRadius=new CornerRadius(16),Padding=new Thickness(11,8,11,8),Margin=new Thickness(3,3,3,6),Child=p});return p;}
 static void choices(Panel parent,string caption,string[] values,string initial,Action<string> pick){
 var r=new DockPanel{Margin=new Thickness(0,3,0,3)};parent.Children.Add(r);
 var t=label(r,caption,13,"#526A70");t.Width=43;t.VerticalAlignment=VerticalAlignment.Center;
 var wrap=new WrapPanel();r.Children.Add(wrap);
 Action<string> paint=null;paint=value=>{foreach(Button b in wrap.Children){
 bool active=(string)b.Content==value;
 b.Background=ink(active?"#526E43":"#EDF2EA");b.Foreground=ink(active?"White":"#425C49");}};
 foreach(string v in values){string x=v;var b=btn(wrap,x,()=>{pick(x);paint(x);});b.Padding=new Thickness(11,6,11,6);}
 paint(initial);}
 void edit(Job j){
 editing=true;body.Children.Clear();scroll.ScrollToTop();
 var bar=row(body);var h1=label(bar,jobs.Contains(j)?"编辑任务":"新建任务",18);h1.FontWeight=FontWeights.SemiBold;
 var hint=label(bar,"首行写标题，换行添加子任务",12,"#576F76");hint.VerticalAlignment=VerticalAlignment.Center;
 var area=paper(body);var title=box(area,j.title,78);title.BorderThickness=new Thickness(0);title.Background=Brushes.Transparent;title.Padding=new Thickness(2);title.FocusVisualStyle=null;title.Margin=new Thickness(2);
 var draftPics=new List<string>(j.pictures);
 var addPic=attach(title,area,draftPics,true);pasteButton(bar,addPic);menu(title,"粘贴",()=>{if(!pastePicture(addPic))title.Paste();});menu(title,"复制",()=>title.Copy());
 var opts=paper(body);string selected=category(j),k=j.kind,a=j.start,b=j.end,h=j.time;
 var ids=groups.Concat(new[]{"未分组"}).ToArray();choices(opts,"分组",ids.Select(caption).ToArray(),caption(selected),v=>selected=ids.Single(id=>caption(id)==v));
 opts.Children.Add(new Border{Height=1,Background=ink("#E8EFE9"),Margin=new Thickness(5,2,5,2)});
 Action refresh=null;
 choices(opts,"规则",new[]{"长期进行","每日重复","限时完成"},k=="每日"?"每日重复":k=="截止"?"限时完成":"长期进行",v=>{k=v=="每日重复"?"每日":v=="限时完成"?"截止":"贯穿";refresh();});
 var when=paper(body);var dates=row(when);
 var first=new StackPanel{Width=178};var last=new StackPanel{Width=178};dates.Children.Add(first);dates.Children.Add(last);
 var startLabel=label(first,"开始日期",12,"#526A70");var endLabel=label(last,"截止日期",12,"#526A70");
 var start=btn(first,"",()=>calendar(a,v=>{a=v;refresh();}));
 var end=btn(last,"",()=>calendar(b,v=>{b=v;refresh();}));
 var tr=row(when);tr.Margin=new Thickness(0,6,0,0);var reminder=label(tr,"提醒时间",13);reminder.VerticalAlignment=VerticalAlignment.Center;
 var time=btn(tr,"",()=>clock(h,v=>{h=v;refresh();}));time.Width=115;
 foreach(var field in new[]{start,end,time}){field.Height=34;field.Background=ink("#E5EFF5");}
 refresh=delegate{
 startLabel.Text=k=="每日"?"开始日期  ·  必选":"开始日期";
 endLabel.Text=k=="贯穿"?"结束日期":k=="每日"?"结束日期  ·  必选":"截止日期  ·  必选";
 start.Content=a==""?"选择日期   ＋":a;end.Content=b==""?"选择日期   ＋":b;
 time.Content=h==""?(k=="每日"?"选择时间":"不提醒"):h;
 status.Text=k=="每日"?"每天按所选时间提醒，请保持喵记运行":"设置提醒后，请保持喵记运行";};refresh();
 var r=row(body);r.Margin=new Thickness(0,4,0,0);var submit=btn(r,"保存任务",delegate{
 if(title.Text.Trim()==""){status.Text="请填写任务标题";title.Focus();return;}
 if(a!=""&&b!=""&&String.CompareOrdinal(a,b)>0){status.Text="结束日期不能早于开始日期";return;}
 if(k=="每日"&&(a==""||b==""||h=="")){status.Text="每日任务需要开始日期、结束日期和提醒时间";return;}
 if((k=="截止"||h!="")&&b==""){status.Text="请选择结束或截止日期";return;}
 if(j.title!=title.Text.Trim())j.checks.Clear();
 j.pictures=draftPics;j.group=selected;j.title=title.Text.Trim();j.kind=k;j.start=a;j.end=b;j.time=h;j.alert="";
 if(!jobs.Contains(j))jobs.Add(j);save();show(page);},true);
 submit.Width=140;submit.Height=35;btn(r,"取消",()=>show(page));if(jobs.Contains(j))btn(r,"删除",delegate{if(confirm("删除这条任务？","任务及其完成记录将一起删除。","取消","删除任务")){jobs.Remove(j);save();show(page);}});
 title.Focus();}

 public class Idea {public bool BodyImages;public List<string> pictures=new List<string>();public string stamp="",text="";public bool pinned;}
 List<Idea> ideas;

 StackPanel blocks;
 List<string> mainPics=new List<string>();
 Action<string> mainAttach,activeAttach;
 Idea selectedCard;
 List<Idea> storedIdeas(){
 var list=ideas.ToList();if(mainPics.Count>0)list.Add(new Idea{BodyImages=true,pictures=mainPics});return list;}
 bool loadBlocks(){
 try{
 if(File.Exists(file(blockFile())))ideas=json.Deserialize<List<Idea>>(read(blockFile()));
 else{
 string old=page==1?read("ideas.txt"):"";ideas=new List<Idea>();
 if(!String.IsNullOrWhiteSpace(old))ideas.Add(new Idea{stamp="原有笔记",text=old});}
 if(ideas==null||ideas.Any(x=>x==null))throw new InvalidDataException();
 var main=ideas.FirstOrDefault(x=>x.BodyImages);if(main!=null){mainPics=main.pictures;ideas.Remove(main);}
 return true;
 }catch{ideas=null;status.Text="分块读取失败，原文件已保留";return false;}}
 void addBlock(){
 var item=new Idea{stamp=DateTime.Now.ToString("yyyy.MM.dd   HH:mm")};
 ideas.Insert(0,item);dirty=true;renderBlocks(item);flush();}
 void ideaBoard(){
 if(!loadBlocks())return;
 blocks=new StackPanel();body.Children.Add(blocks);renderBlocks(null);}
 void renderBlocks(Idea focus){
 blocks.Children.Clear();activeAttach=mainAttach;
 if(kindNow=="分块"){
 var top=new DockPanel{Margin=new Thickness(2,2,2,8)};
 blocks.Children.Add(top);
 var add=btn(top,page==1?"＋ 新灵感":"＋ 分块",addBlock,true);
 DockPanel.SetDock(add,Dock.Right);var pasteRow=row(top);DockPanel.SetDock(pasteRow,Dock.Right);pasteButton(pasteRow,pictureBlock);
 var heading=label(top,sheets[page].Name+"   ·   "+ideas.Count,17);heading.FontWeight=FontWeights.SemiBold;
 if(ideas.Count==0){var empty=paper(blocks);label(empty,"点击上方的 ＋，开始记录第一张卡片。",14);}}
 else{
 fitEditor(note,mainPics);
 if(ideas.Count>0)label(blocks,"分块   ·   "+ideas.Count,14).FontWeight=FontWeights.SemiBold;}
 int index=0;TextBox target=null;
 foreach(var item in ideas.OrderByDescending(x=>x.pinned)){
 var card=paper(blocks);
 var header=new DockPanel();card.Children.Add(header);
 var actions=row(header);DockPanel.SetDock(actions,Dock.Right);
 Action erase=delegate{ideas.Remove(item);dirty=true;renderBlocks(null);flush();};
 Action remove=delegate{
 if(item.pictures.Count==0&&String.IsNullOrWhiteSpace(item.text)){erase();return;}
 var dialog=overlay();label(dialog,"删除这个分块？",18);label(dialog,"其他内容会保留。",13);
 var r=row(dialog);btn(r,"取消",dismiss,true);btn(r,"删除",delegate{dismiss();erase();});};
 var pin=btn(actions,item.pinned?"取消置顶":"置顶",delegate{item.pinned=!item.pinned;dirty=true;renderBlocks(item);flush();});
 if(item.pinned)pin.Background=ink("#F8E8B7");
 var del=btn(actions,"删除",remove);del.Background=Brushes.Transparent;del.Foreground=ink("#806059");
 string accent=item.pinned?"#DEB956":new[]{"#7C9559","#779EBD","#BDBB55"}[index++%3];
 header.Children.Add(new Border{Width=7,Height=15,CornerRadius=new CornerRadius(4),Background=ink(accent),Margin=new Thickness(5,0,4,0)});
 var date=label(header,item.stamp,12,"#526D79");date.VerticalAlignment=VerticalAlignment.Center;
 menu(header,"删除分块",remove);
 var field=new Grid();card.Children.Add(field);
 var hint=label(field,page==1?"写下想法、论文线索或想验证的问题…":"在这里记录…",14,"#78908A");hint.IsHitTestVisible=false;hint.Margin=new Thickness(6,10,0,0);
 var entryBox=box(field,item.text,70,kindNow=="密码");var place=attach(entryBox,card,item.pictures,false,item);configureEditor(entryBox,place);
 if(selectedCard==item)activeAttach=place;
 entryBox.GotKeyboardFocus+=delegate{activeAttach=place;selectedCard=item;};
 fitEditor(entryBox,item.pictures);
 entryBox.Background=Brushes.Transparent;entryBox.FocusVisualStyle=null;entryBox.BorderThickness=new Thickness(0);
 entryBox.Padding=new Thickness(0,3,0,4);entryBox.FontSize=15;TextBlock.SetLineHeight(entryBox,24);
 entryBox.SelectionBrush=ink("#9DBDD2");
 hint.Visibility=entryBox.Text==""?Visibility.Visible:Visibility.Collapsed;
 entryBox.TextChanged+=delegate{item.text=entryBox.Text;touch=DateTime.Now;hint.Visibility=item.text==""?Visibility.Visible:Visibility.Collapsed;dirty=true;status.Text="正在编辑";};
 if(item==focus)target=entryBox;
 }
 status.Text=kindNow=="密码"?"正文和分块均加密保存":"自动保存到本机";
 if(target!=null){target.Focus();Dispatcher.BeginInvoke(new Action(()=>{if(target.IsLoaded)target.BringIntoView();}),DispatcherPriority.Loaded);}
 }
 bool flush(){
 if(!dirty)return true;
 try{if(kindNow=="密码")put(vaultFile(),sealDoc(secret(),salt,key));else{
 if(kindNow=="笔记")put(docFile(),note.Text);
 if(mainPics.Count>0||ideas.Count>0||File.Exists(file(blockFile())))put(blockFile(),json.Serialize(storedIdeas()));}dirty=false;status.Text="已保存到本机";return true;}
 catch{status.Text="保存失败，请检查磁盘后重试";return false;}}
 static string encodeImage(BitmapSource src){
 var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(src));
 using(var ms=new MemoryStream()){encoder.Save(ms);return Convert.ToBase64String(ms.ToArray());}}
 static BitmapImage decodeImage(string value,int size){
 using(var ms=new MemoryStream(Convert.FromBase64String(value))){
 var pic=new BitmapImage();pic.BeginInit();pic.CacheOption=BitmapCacheOption.OnLoad;
 if(size>0)pic.DecodePixelWidth=size;pic.StreamSource=ms;pic.EndInit();pic.Freeze();return pic;}}
 static DataObject imageData(string value,bool secretPage){
 var data=new DataObject();var pic=decodeImage(value,0);data.SetImage(pic);
 data.SetData("PNG",new MemoryStream(Convert.FromBase64String(value)),false);
 if(secretPage)data.SetData("ExcludeClipboardContentFromMonitorProcessing",new MemoryStream(new byte[]{1}),false);
 return data;}
 void copyPicture(string value){
 try{Clipboard.SetDataObject(imageData(value,kindNow=="密码"),true);status.Text="图片已复制";touch=DateTime.Now;}
 catch{status.Text="剪贴板繁忙，请重试";}}
 void gallery(Panel parent,List<string> pictures,Action changed,Idea owner=null){
 parent.Children.Clear();
 foreach(string data in pictures){
 var preview=new Image{MaxHeight=194,Margin=new Thickness(4),Stretch=Stretch.Uniform,Cursor=Cursors.Hand,ToolTip="点击放大，右键复制"};
 try{preview.Source=decodeImage(data,680);}catch{label(parent,"图片暂时无法显示");continue;}
 RenderOptions.SetBitmapScalingMode(preview,BitmapScalingMode.HighQuality);
 parent.Children.Add(preview);
 var buttons=row(parent);buttons.HorizontalAlignment=HorizontalAlignment.Right;
 Action zoom=delegate{
 if(viewer!=null)return;
 var win=new Window{Owner=panel,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Background=ink("#141E21"),Topmost=true,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=420,Height=420,FontFamily=panel.FontFamily};
 var p=new Grid();win.Content=p;var src=decodeImage(data,0);
 double vw=420,vh=420,fit=Math.Min(vw/src.PixelWidth,vh/src.PixelHeight);
 double w=src.PixelWidth*fit,h=src.PixelHeight*fit,z=1,left=0,top=0;
 var view=new Canvas{Width=vw,Height=vh,ClipToBounds=true,Background=Brushes.Transparent};
 var full=new Image{Source=src,Stretch=Stretch.Fill};view.Children.Add(full);p.Children.Add(view);
 var actions=new StackPanel{Orientation=Orientation.Horizontal};
 var controls=new Border{Child=actions,Background=ink("#EC233436"),CornerRadius=new CornerRadius(18),Padding=new Thickness(12,4,8,4),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,15)};
 p.Children.Add(controls);var info=label(actions,"",14,"#FAFFFA");info.VerticalAlignment=VerticalAlignment.Center;
 Action paint=delegate{
 double width=w*z,height=h*z;
 left=width<=vw?(vw-width)/2:Math.Max(vw-width,Math.Min(0,left));
 top=height<=vh?(vh-height)/2:Math.Max(vh-height,Math.Min(0,top));
 full.Width=width;full.Height=height;Canvas.SetLeft(full,left);Canvas.SetTop(full,top);
 view.Cursor=z>1?Cursors.Hand:Cursors.Arrow;
 info.Text=Math.Round(z*100)+"%   ·   滚轮缩放，按住左键拖动";
 touch=DateTime.Now;};
 paint();
 win.PreviewMouseWheel+=(sender,e)=>{
 e.Handled=true;var pos=e.GetPosition(view);
 double next=Math.Max(1,Math.Min(32,z*Math.Pow(1.2,e.Delta/120.0)));
 left=pos.X-(pos.X-left)*next/z;top=pos.Y-(pos.Y-top)*next/z;
 z=next;paint();};
 Point? anchor=null;
 view.MouseLeftButtonDown+=(sender,e)=>{anchor=e.GetPosition(view);view.CaptureMouse();e.Handled=true;};
 view.MouseMove+=(sender,e)=>{if(anchor.HasValue&&view.IsMouseCaptured){
 var pos=e.GetPosition(view);left+=pos.X-anchor.Value.X;top+=pos.Y-anchor.Value.Y;anchor=pos;paint();}};
 view.MouseLeftButtonUp+=(sender,e)=>{view.ReleaseMouseCapture();anchor=null;e.Handled=true;};
 view.LostMouseCapture+=delegate{anchor=null;};

 btn(actions,"复位",delegate{z=1;paint();});btn(actions,"复制图片",()=>copyPicture(data));btn(actions,"关闭  Esc",win.Close,true);
 p.SizeChanged+=delegate{
 vw=view.Width=Math.Max(1,p.ActualWidth);vh=view.Height=Math.Max(1,p.ActualHeight);
 fit=Math.Min(vw/src.PixelWidth,vh/src.PixelHeight);w=src.PixelWidth*fit;h=src.PixelHeight*fit;z=1;paint();};
 win.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape){e.Handled=true;win.Close();}};
 win.Closed+=delegate{viewer=null;};
 win.Deactivated+=delegate{if(viewer==win&&win.IsVisible){win.Hide();win.Dispatcher.BeginInvoke(new Action(()=>{if(viewer==win)win.Close();}));if(key!=null)show(page);}};
 viewer=win;win.Show();win.WindowState=WindowState.Maximized;win.Activate();};
 preview.MouseLeftButtonUp+=delegate{zoom();};menu(preview,"复制图片",()=>copyPicture(data));
 btn(buttons,"查看",zoom);btn(buttons,"复制图片",()=>copyPicture(data));
 if(owner!=null&&mainAttach!=null)btn(buttons,"移到正文",delegate{
 pictures.Remove(data);if(pictures.Count==0&&String.IsNullOrWhiteSpace(owner.text))ideas.Remove(owner);
 selectedCard=null;mainAttach(data);renderBlocks(null);scroll.ScrollToTop();});
 if(changed!=null)btn(buttons,"移除",delegate{
 var prompt=overlay();label(prompt,"移除这张图片？",17);var line=row(prompt);
 btn(line,"取消",dismiss,true);btn(line,"移除",delegate{dismiss();pictures.Remove(data);gallery(parent,pictures,changed,owner);changed();});});
 }}
 void pictureBlock(string data){
 if(activeAttach!=null){activeAttach(data);return;}
 if(ideas.Count>0){status.Text="请先点击要贴图的分块";return;}
 var item=new Idea{stamp=DateTime.Now.ToString("yyyy.MM.dd   HH:mm")};item.pictures.Add(data);ideas.Insert(0,item);dirty=true;renderBlocks(item);flush();}
 bool pastePicture(Action<string> add){
 try{
 BitmapSource image=null;
 if(Clipboard.ContainsData("PNG")){
 var stream=Clipboard.GetData("PNG") as Stream;
 if(stream!=null){if(stream.CanSeek)stream.Position=0;image=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);}}
 if(image==null&&Clipboard.ContainsImage())image=Clipboard.GetImage();
 if(image==null)return false;
 add(encodeImage(image));touch=DateTime.Now;return true;
 }catch{status.Text="图片粘贴失败，请重新截图后重试";return true;}}
 void pasteButton(Panel p,Action<string> add){
 var button=btn(p,"贴图",delegate{if(!pastePicture(add))status.Text="请先截图或复制图片";});button.ToolTip="粘贴剪贴板里的图片（Ctrl + V）";}
 void pasteKeys(TextBox field,Action<string> add){
 field.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.V&&Keyboard.Modifiers==ModifierKeys.Control&&shade==null&&pastePicture(add))e.Handled=true;};}
 void fitEditor(TextBox field,List<string> pictures){
 bool main=field==note;
 bool picture=pictures.Count>0;
 double max=main?Math.Max(180,panel.Height-312):265;
 field.Height=Double.NaN;field.MaxHeight=max;
 field.MinHeight=picture?29:(main?(ideas.Count==0?max:128):62);
 field.Margin=picture?new Thickness(4,2,4,0):new Thickness(4);
 }
 Action<string> attach(TextBox field,StackPanel parent,List<string> pictures,bool isTask,Idea owner=null){
 var tray=new StackPanel();parent.Children.Add(tray);
 Action changed=delegate{if(isTask)status.Text="点击保存任务以保留图片";else{fitEditor(field,pictures);dirty=true;flush();}};
 Action<string> add=data=>{pictures.Add(data);gallery(tray,pictures,changed,owner);changed();tray.BringIntoView();};
 gallery(tray,pictures,changed,owner);pasteKeys(field,add);return add;}
 void doc(string content){
 if(kindNow!="密码"&&!loadBlocks())return;
 body.Children.Clear();var bar=row(body);
 if(kindNow!="密码"){btn(bar,"＋ 插入日期",delegate{note.SelectedText="\r\n"+DateTime.Now.ToString("yyyy-MM-dd HH:mm")+"   \r\n";note.CaretIndex=note.SelectionStart+note.SelectionLength;note.Focus();});}
 else {btn(bar,"立即锁定",()=>show(page),true);btn(bar,"修改口令",changePin);}
 btn(bar,"＋ 分块",addBlock);pasteButton(bar,pictureBlock);btn(bar,"保存",()=>flush());
 var paper=new StackPanel();
 body.Children.Add(new Border{Background=ink("#FFFDF8"),CornerRadius=new CornerRadius(16),Child=paper,Padding=new Thickness(12),Margin=new Thickness(3,10,3,0)});
 var heading=label(paper,kindNow=="密码"?"私人文档":sheets[page].Name,18);heading.FontWeight=FontWeights.SemiBold;
 label(paper,kindNow=="密码"?"离开窗口或闲置 2 分钟后锁定":kindNow=="分块"?"论文线索   ·   疑问   ·   下一步":"自由记录   ·   自动保存",12,"#526D79");
 paper.Children.Add(new Border{Height=2,Background=ink("#BDBB55"),Width=38,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(5,6,0,8)});
 note=box(paper,content,(int)Math.Max(180,panel.Height-312),kindNow=="密码");
 note.Background=Brushes.Transparent;note.BorderThickness=new Thickness(0);note.FocusVisualStyle=null;note.Padding=new Thickness(0,3,0,3);note.FontSize=15;TextBlock.SetLineHeight(note,25);note.SelectionBrush=ink("#779EBD");
 mainAttach=attach(note,paper,mainPics,false);activeAttach=mainAttach;
 note.GotKeyboardFocus+=delegate{selectedCard=null;activeAttach=mainAttach;};
 configureEditor(note,mainAttach);
 blocks=new StackPanel();body.Children.Add(blocks);renderBlocks(null);
  note.TextChanged+=delegate{dirty=true;touch=DateTime.Now;status.Text="正在编辑";};note.Focus();}
 void configureEditor(TextBox note,Action<string> add){
  if(kindNow=="密码"){
 note.AllowDrop=false;
 DataObject.AddCopyingHandler(note,(o,e)=>{
 if(e.IsDragDrop){e.CancelCommand();return;}
 e.DataObject.SetData("ExcludeClipboardContentFromMonitorProcessing",new MemoryStream(new byte[]{1}),false);
 touch=DateTime.Now;
 });
 note.PreviewMouseDown+=delegate{touch=DateTime.Now;};
 }
 var editor=note;
 menu(editor,"复制",()=>editor.Copy());
 menu(editor,"粘贴",()=>{if(!pastePicture(add))editor.Paste();});
 menu(editor,"剪切",()=>editor.Cut());
 menu(editor,"全选",()=>editor.SelectAll());
}
 static bool validPin(string pin){return Regex.IsMatch(pin,@"\A[0-9]{6}\z");}
 void changePin(){
 if(key==null||!flush())return;
 touch=DateTime.Now;
 var p=overlay();label(p,"设置 6 位数字口令",18);
 label(p,"仅修改私人文档的解锁口令。请避开生日和连续数字。",13);
 var first=new PasswordBox{Margin=new Thickness(5),Padding=new Thickness(8)};
 var second=new PasswordBox{Margin=new Thickness(5),Padding=new Thickness(8)};
 p.Children.Add(first);label(p,"再次输入新口令",13);p.Children.Add(second);
 var msg=label(p,"",13,"#994734");
 Action apply=delegate{
 if(!validPin(first.Password)||first.Password!=second.Password){msg.Text="请两次输入相同的 6 位数字";return;}
 if(key==null||kindNow!="密码"||note==null)return;
 byte[] next=new byte[16],newKey=null;
 try{
 using(var rng=RandomNumberGenerator.Create())rng.GetBytes(next);
 newKey=derive(first.Password,next);
 string encrypted=sealDoc(secret(),next,newKey);
 if(openDoc(Convert.FromBase64String(encrypted),newKey)!=secret())throw new CryptographicException();
 put(vaultFile(),encrypted);
 }catch{if(newKey!=null)Array.Clear(newKey,0,newKey.Length);msg.Text="保存失败，原口令未变";return;}
 first.Clear();second.Clear();Array.Clear(key,0,key.Length);salt=next;key=newKey;dirty=false;touch=DateTime.Now;
 dismiss();status.Text="已更新口令，下次用 6 位数字解锁";note.Focus();};
 var r=row(p);btn(r,"保存新口令",apply,true);btn(r,"取消",dismiss);
 second.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)apply();};first.Focus();}
 void vault(){
 bool fresh=!File.Exists(file(vaultFile()));
 label(body,fresh?"设置 6 位数字口令":"私人文档已锁定",21);
 label(body,fresh?"仅限当前 Windows 账户，忘记口令无法恢复。":"请输入现有口令。解锁后可点「修改口令」改用 6 位数字。",13);
 var pw=new PasswordBox{Margin=new Thickness(5),Padding=new Thickness(8)};body.Children.Add(pw);
 var again=new PasswordBox{Margin=new Thickness(5),Padding=new Thickness(8)};
 if(fresh){label(body,"再次输入 6 位数字",13);body.Children.Add(again);}
 Action unlock=delegate{
 if(fresh&&(!validPin(pw.Password)||pw.Password!=again.Password)){status.Text="请两次输入相同的 6 位数字";return;}
 try{
 var b=fresh?new byte[16]:Convert.FromBase64String(read(vaultFile()));
 if(fresh)using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);
 salt=b.Take(16).ToArray();var k=derive(pw.Password,salt);pw.Clear();again.Clear();
 string s=fresh?"":openDoc(b,k);
 if(fresh)put(vaultFile(),sealDoc("",salt,k));
 key=k;touch=DateTime.Now;status.Text="已解锁";openSecret(s);
 }catch{status.Text="无法解锁，请检查口令、账户或文件";}};
 btn(body,fresh?"创建文档":"解锁",unlock,true);pw.KeyDown+=(o,e)=>{if(e.Key==Key.Enter&&!fresh)unlock();};pw.Focus();}
 public class Sheet{public string Kind;public string Name;public bool Hidden;}
 List<Sheet> sheets=new List<Sheet>{new Sheet{Name="工作"},new Sheet{Name="灵感"},new Sheet{Name="密码"}};
 ScrollViewer strip,scroll;
 List<int> visible(){return Enumerable.Range(0,sheets.Count).Where(i=>!sheets[i].Hidden).ToList();}
 string docFile(){return "note-"+page+".txt";}
 bool managing;
 void go(int n){
 if(editing&&!managing&&!discardChanges())return;
 show(n);}
 void step(int dir){var v=visible();go(v[(v.IndexOf(page)+dir+v.Count)%v.Count]);}
 void persist(int n){put("pages.json",json.Serialize(sheets));show(n);}

 void manage(bool add){
 if(editing&&!managing&&!discardChanges())return;
 if(!flush())return;
 show(page);managing=editing=true;body.Children.Clear();
 label(body,add?"新建主题":"管理页签",19).FontWeight=FontWeights.SemiBold;
 label(body,add?"给主题取个名字，再选择页面模板。":"移除只隐藏页签，内容会保留。",13,"#526F78");
 var nameWrap=paper(body);var name=box(nameWrap,add?"":sheets[page].Name,35);name.Background=Brushes.Transparent;name.BorderThickness=new Thickness(0);name.FocusVisualStyle=null;name.Margin=new Thickness(1);name.MaxLength=12;
 string template="笔记";
 if(add){
 var options=paper(body);label(options,"页面模板",15).FontWeight=FontWeights.SemiBold;
 var tiles=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};options.Children.Add(tiles);
 Action repaint=delegate{foreach(Button tile in tiles.Children){
 bool on=template==(string)tile.Tag;tile.Background=ink(on?"#526E43":"#EAF2F6");tile.Foreground=ink(on?"White":"#315568");}};
 foreach(var spec in new[]{"任务|分组、截止与提醒","密码|独立口令，加密保存","笔记|整页书写，可加分块","分块|一条想法一张卡片"}){
 var fields=spec.Split('|');string id=fields[0];
 var tile=btn(tiles,"",()=>{template=id;repaint();});tile.Tag=id;tile.Height=74;
 var inner=new StackPanel();inner.Children.Add(new TextBlock{Text=id+"页",FontSize=16,FontWeight=FontWeights.SemiBold});
 inner.Children.Add(new TextBlock{Text=fields[1],FontSize=12,Margin=new Thickness(0,5,0,0)});tile.Content=inner;}
 repaint();label(options,"仅密码页加密。每个主题单独保存内容。",12,"#526D79");}
 var r=row(body);
 Action apply=delegate{
 string s=name.Text.Trim();
 if(s==""||sheets.Where((t,i)=>add||i!=page).Any(t=>t.Name==s)){status.Text="请输入不重复的名称";return;}
 if(add){sheets.Add(new Sheet{Name=s,Kind=template});persist(sheets.Count-1);}
 else{sheets[page].Name=s;persist(page);}
 };
 var create=btn(r,add?"添加主题":"改名",apply,true);if(add){create.Width=132;create.Height=34;status.Text="选好模板后，输入名称即可添加";}
 if(!add&&visible().Count>1)btn(r,"移除此页",delegate{sheets[page].Hidden=true;persist(visible()[0]);});
 btn(r,"取消",()=>show(page));
 if(!add){
 label(body,"全部页面",15);
 for(int i=0;i<sheets.Count;i++){
 int x=i;var line=row(body);
 var t=label(line,sheets[x].Name,14);t.Width=177;
 label(line,typeAt(x),12,"#567279");
 if(sheets[x].Hidden)btn(line,"恢复",delegate{sheets[x].Hidden=false;persist(x);});
 else btn(line,"打开",()=>show(x));}}
 name.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)apply();};name.Focus();name.SelectAll();}
 static ControlTemplate pill=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
 <Border Name='shell' CornerRadius='13' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='shell' Property='Opacity' Value='0.76'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='shell' Property='Opacity' Value='0.52'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 void drawTabs(){
 managing=false;Button current=null;
 foreach(int i in visible()){int x=i;
 var b=btn(nav,sheets[x].Name,()=>go(x),x==page);
 menu(b,"删除页签",()=>removeTab(x),visible().Count>1);
 b.FontSize=14;b.Padding=new Thickness(13,7,13,7);
 if(x==page){current=b;b.FontWeight=FontWeights.SemiBold;}
 else b.Background=Brushes.Transparent;
 }
 if(current!=null)Dispatcher.BeginInvoke(new Action(()=>{if(current.IsLoaded)current.BringIntoView();}),DispatcherPriority.Loaded);
 }
 DateTime lastWheel;int wheel;
 IntPtr wheelHook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
 if(shade==null&&msg==0x20e){
 var now=DateTime.Now;int d=(short)(w.ToInt64()>>16);
 if((now-lastWheel).TotalMilliseconds>220)wheel=0;lastWheel=now;
 if(wheel!=int.MaxValue){wheel+=d;if(Math.Abs(wheel)>=45){int sign=Math.Sign(wheel);wheel=int.MaxValue;Dispatcher.BeginInvoke(new Action(()=>step(sign)));}}
 handled=true;}return IntPtr.Zero;}
 bool swipe(Point start,Point end){
 var d=end-start;if(Math.Abs(d.X)<32||Math.Abs(d.X)<Math.Abs(d.Y)*1.6)return false;step(d.X<0?1:-1);return true;}
 void gestures(FrameworkElement banner){
 Point? origin=null;
 panel.PreviewMouseLeftButtonDown+=(o,e)=>{
 origin=null;if(shade!=null||e.StylusDevice!=null)return;
 for(DependencyObject t=e.OriginalSource as DependencyObject;t is Visual;t=VisualTreeHelper.GetParent(t))
 if(t is TextBox||t is PasswordBox||t is ComboBox||t is System.Windows.Controls.Primitives.ScrollBar)return;
 origin=e.GetPosition(panel);};
 panel.PreviewMouseLeftButtonUp+=(o,e)=>{if(origin.HasValue){Point s=origin.Value;origin=null;if(swipe(s,e.GetPosition(panel))){e.Handled=true;Mouse.Capture(null);}}};
 Point? finger=null;
 panel.PreviewTouchDown+=(o,e)=>{finger=e.GetTouchPoint(panel).Position;};
 panel.PreviewTouchUp+=(o,e)=>{if(shade==null&&finger.HasValue&&swipe(finger.Value,e.GetTouchPoint(panel).Position))e.Handled=true;finger=null;};
 panel.SourceInitialized+=delegate{((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(panel)).AddHook(wheelHook);};
 panel.PreviewMouseWheel+=(o,e)=>{if(shade==null&&(banner.IsMouseOver||strip.IsMouseOver||Keyboard.Modifiers==ModifierKeys.Shift)){e.Handled=true;step(e.Delta<0?1:-1);}};
 panel.PreviewKeyDown+=(o,e)=>{if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.Tab){step(1);e.Handled=true;}};}
 void show(int n){
 dismiss();
 if(!flush())return;
 if(key!=null){Array.Clear(key,0,key.Length);key=null;note.Clear();dirty=false;}
 note=null;mainPics=new List<string>();mainAttach=activeAttach=null;selectedCard=null;ideas=null;blocks=null;page=n;editing=false;body.Children.Clear();nav.Children.Clear();status.Text="";
 drawTabs();
 status.Text="左右拖动顶部翻页    ·    Ctrl + Tab 切换";
 if(kindNow=="任务"){selectTasks();tasks();}else if(kindNow=="密码")vault();else if(kindNow=="分块")ideaBoard();else doc(read(docFile()));
 scroll.ScrollToTop();}
 void hide(){if(!flush())return;if(kindNow=="密码")show(page);panel.Hide();}
 void tick(){
 flush();
 if(key!=null&&(DateTime.Now-touch).TotalMinutes>=2){if(viewer!=null)viewer.Close();show(page);}
 bool rollover=day!=Today();day=Today();
 foreach(int i in visible().Where(i=>typeAt(i)=="任务")){
 var list=loadTasks(i).tasks;
 if(rollover){foreach(var task in list.Where(x=>x.kind=="每日"))task.checks.Clear();put(scoped(i,"jobs.json"),json.Serialize(list));if(page==i&&!editing)show(i);}
 foreach(var j in list.Where(x=>active(x)&&!done(x)&&x.time!=""&&x.alert!=due(x))){
 DateTime dt;if(DateTime.TryParse(due(j),out dt)&&dt.Date==DateTime.Today&&dt<=DateTime.Now){
 j.alert=due(j);put(scoped(i,"jobs.json"),json.Serialize(list));mark.Visibility=Visibility.Visible;System.Media.SystemSounds.Asterisk.Play();break;}}}
 }
 Cat(){
 if(File.Exists(file("pages.json")))sheets=json.Deserialize<List<Sheet>>(read("pages.json"));page=visible()[0];
 foreach(int i in visible().Where(i=>typeAt(i)=="任务"))loadTasks(i);
 WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;ShowInTaskbar=false;ResizeMode=ResizeMode.NoResize;Width=82;Height=84;Title="喵记";
 var area=SystemParameters.WorkArea;Left=area.Right-112;Top=area.Bottom-175;
 var cat=new Grid{Background=Brushes.Transparent};
 var bitmap=new System.Windows.Media.Imaging.BitmapImage();
 using(var stream=typeof(Cat).Assembly.GetManifestResourceStream("Kitten.png")){
 bitmap.BeginInit();bitmap.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
 bitmap.DecodePixelWidth=256;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();}
 Icon=bitmap;var kitten=new Image{Source=bitmap,Stretch=Stretch.Uniform};
 RenderOptions.SetBitmapScalingMode(kitten,BitmapScalingMode.HighQuality);
 cat.Children.Add(kitten);
 Content=cat;Cursor=Cursors.Hand;ToolTip="喵记 · 点击展开，拖动换位置";
 mark=new TextBlock{Text="●",Foreground=Brushes.Tomato,HorizontalAlignment=HorizontalAlignment.Right,FontSize=22,Visibility=Visibility.Hidden};cat.Children.Add(mark);
 panel=new Window{Icon=bitmap,Title="喵记",Width=428,Height=Math.Min(623,area.Height-10),Topmost=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Background=ink("#F8F7F1"),FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14};
 panel.Background=Brushes.Transparent;panel.AllowsTransparency=true;
 var dock=new DockPanel{Margin=new Thickness(14,12,14,8)};
 var bg=new LinearGradientBrush();bg.StartPoint=new Point(0,0);bg.EndPoint=new Point(.3,1);
 bg.GradientStops.Add(new GradientStop(Color.FromRgb(197,222,233),0));
 bg.GradientStops.Add(new GradientStop(Color.FromRgb(230,239,219),.21));
 bg.GradientStops.Add(new GradientStop(Color.FromRgb(246,248,242),.52));
 surface=new Grid();panel.Content=surface;surface.Children.Add(new Border{CornerRadius=new CornerRadius(22),Background=bg,Child=dock,BorderBrush=ink("#9DBDD2"),BorderThickness=new Thickness(1)});
 var head=new DockPanel{Height=54,Background=Brushes.Transparent,ToolTip="左右拖动或滚动翻页"};dock.Children.Add(head);DockPanel.SetDock(head,Dock.Top);
 var ops=row(head);DockPanel.SetDock(ops,Dock.Right);
 btn(ops,"收起",hide);btn(ops,"退出",delegate{if(flush()){closing=true;Application.Current.Shutdown();}});
 var hero=row(head);hero.VerticalAlignment=VerticalAlignment.Center;
 hero.Children.Add(new Image{Source=bitmap,Width=46,Margin=new Thickness(3,0,6,0)});
 label(hero,"喵记",21).FontWeight=FontWeights.Bold;
 var date=label(hero,DateTime.Now.ToString("M/d ddd"),12,"#405F68");date.VerticalAlignment=VerticalAlignment.Center;
 var line=new DockPanel{Margin=new Thickness(0,6,0,12),Background=Brushes.Transparent};
 dock.Children.Add(line);DockPanel.SetDock(line,Dock.Top);
 var left=row(line);btn(left,"‹",()=>step(-1)).ToolTip="上一页";
 var right=row(line);DockPanel.SetDock(right,Dock.Right);
 btn(right,"›",()=>step(1)).ToolTip="下一页";
 var plus=btn(right,"＋",()=>manage(true));plus.Background=ink("#DEB956");plus.ToolTip="新建主题";
 btn(right,"管理",()=>manage(false)).ToolTip="改名、移除、恢复页签";
 nav=new StackPanel{Orientation=Orientation.Horizontal};
 strip=new ScrollViewer{Content=nav,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
 line.Children.Add(strip);
 status=label(dock,"",12,"#506D73");DockPanel.SetDock(status,Dock.Bottom);
 body=new StackPanel{Background=Brushes.Transparent};scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};dock.Children.Add(scroll);
 panel.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=(Style)XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
 <Setter Property='Width' Value='8'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
 <Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
 <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0'/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb MinHeight='24'><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Margin='2,0' Background='#90AC7C' CornerRadius='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0'/></Track.IncreaseRepeatButton>
 </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>");
 gestures(head);
 panel.Deactivated+=delegate{if(viewer==null&&key!=null)show(page);};
 panel.PreviewKeyDown+=(o,e)=>{touch=DateTime.Now;if(e.Key==Key.V&&Keyboard.Modifiers==ModifierKeys.Control&&shade==null&&(kindNow=="分块"||mainAttach!=null)&&!managing&&ideas!=null&&!(Keyboard.FocusedElement is TextBox)&&pastePicture(pictureBlock)){e.Handled=true;return;}if(e.Key==Key.Escape){if(shade!=null)dismiss();else hide();}if(e.Key==Key.S&&Keyboard.Modifiers==ModifierKeys.Control){flush();e.Handled=true;}};
 panel.Closing+=(o,e)=>{if(!closing){e.Cancel=true;hide();}};
 MouseLeftButtonDown+=delegate{double x=Left,y=Top;DragMove();Left=Math.Max(area.Left,Math.Min(Left,area.Right-Width));Top=Math.Max(area.Top,Math.Min(Top,area.Bottom-Height));
 if(Math.Abs(Left-x)+Math.Abs(Top-y)>4)return;
 if(panel.IsVisible){hide();return;}
 panel.Left=Math.Max(area.Left,Left>area.Left+440?Left-436:Math.Min(area.Right-428,Left+86));panel.Top=Math.Max(area.Top,Math.Min(area.Bottom-panel.Height,Top-300));mark.Visibility=Visibility.Hidden;panel.Show();panel.Activate();show(page);};
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=delegate{tick();};timer.Start();
 }
 bool closing;
 [STAThread] static void Main(string[] args){
 Directory.CreateDirectory(root);
 bool first;using(var m=new System.Threading.Mutex(true,"Local\\MeowDoCat01",out first)){
 if(!first)return;
 try{var app=new Application();var c=new Cat();

 app.Run(c);}catch(Exception){MessageBox.Show("喵记运行异常，请检查数据目录。");}}}
}
