using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using Windows.Media.Control;
using F=System.Windows.Forms;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

class SideLyrics:Window {
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int n);
 [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int n,int v);
 static string dir=AppDomain.CurrentDomain.BaseDirectory;
 static HttpClient http=new HttpClient{Timeout=TimeSpan.FromSeconds(10)};
 public class Track {public double duration{get;set;} public string syncedLyrics{get;set;}}
 class Line {public double time;public string text;}
 static async Task<Line[]> Search(string title,string artist,double duration){
 string url="https://lrclib.net/api/search?track_name="+Uri.EscapeDataString(title)+"&artist_name="+Uri.EscapeDataString(artist.Split(',', ';')[0].Trim());
 string json=await http.GetStringAsync(url);
 var tracks=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Track[]>(json);
 double best=double.MaxValue; Line[] result=new Line[0];
 foreach(var v in tracks){
 double diff=Math.Abs(duration-v.duration);
 if(string.IsNullOrEmpty(v.syncedLyrics)||(duration>0 && diff>=6))continue;
 var rows=Regex.Matches(v.syncedLyrics,@"(?m)^\[(\d+):([\d.]+)\][ \t]*(\S.*)$").Cast<Match>().Select(m=>new Line{time=60*int.Parse(m.Groups[1].Value)+double.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture),text=m.Groups[3].Value.Trim()}).OrderBy(l=>l.time).ToArray();
 if(rows.Length==0)continue;
 double end=0,score=diff-.32*Math.Min(60,rows.Length);
 foreach(var row in rows){if(row.time-end<.9)score+=.65;end=row.time;}
 if(duration>0)score+=.25*Math.Max(0,duration*.78-end)+Math.Max(0,end-duration);
 if(score<best){best=score;result=rows;}
 }
 return result;
 }
 Canvas canvas=new Canvas();
 F.NotifyIcon tray=new F.NotifyIcon();
 F.ToolStripItem label;
 int size=25,offset=300;
 string shown="",key="";
 Manager manager;
 Line[] lines=new Line[0];
 bool busy;
 DateTime retry;
 static async Task<T> Read<T>(Windows.Foundation.IAsyncOperation<T> op){
 for(int j=0;op.Status==Windows.Foundation.AsyncStatus.Started;j++){
 if(j>200)throw new TimeoutException();
 await Task.Delay(10);}
 return op.GetResults();
 }
 void Adjust(int n){
 offset=Math.Max(-5000,Math.Min(5000,n));label.Text="歌词提前量 "+offset+" ms";
 try{File.WriteAllText(dir+"offset.txt",offset.ToString());}catch{}
 }
 SideLyrics(){
 Title="SideLyrics · 右侧歌词";WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
 ShowInTaskbar=false;ShowActivated=false;Topmost=true;ResizeMode=ResizeMode.NoResize;Content=canvas;
 var a=SystemParameters.WorkArea;Width=Math.Min(380,a.Width*.29);Height=a.Height*.86;Left=a.Right-Width-16;Top=a.Top+a.Height*.07;
 SourceInitialized+=delegate{var h=new WindowInteropHelper(this).Handle;SetWindowLong(h,-20,GetWindowLong(h,-20)|0x080000A0);};
 canvas.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=6,ShadowDepth=1};
 var menu=new F.ContextMenuStrip();
 tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(SideLyrics).Assembly.Location);
 tray.Text=Title;tray.ContextMenuStrip=menu;
 menu.Items.Add("显示 / 隐藏",null,delegate{if(IsVisible)Hide();else Show();});
 menu.Items.Add("放大",null,delegate{size=Math.Min(40,size+2);shown=null;});
 menu.Items.Add("缩小",null,delegate{size=Math.Max(15,size-2);shown=null;});
 label=menu.Items.Add("");label.Enabled=false;
 try{offset=int.Parse(File.ReadAllText(dir+"offset.txt"));}catch{}
 label.Text="歌词提前量 "+offset+" ms";
 menu.Items.Add("提前 100 ms",null,delegate{Adjust(offset+100);});
 menu.Items.Add("延后 100 ms",null,delegate{Adjust(offset-100);});
 menu.Items.Add("时间归零",null,delegate{Adjust(0);});
 menu.Items.Add("重新匹配",null,delegate{key="";});
 menu.Items.Add("退出",null,delegate{Close();});
 tray.Visible=true;
 var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(80)};
 timer.Tick+=delegate{Tick();};timer.Start();
 Closed+=delegate{timer.Stop();tray.Dispose();};
 }
 void Draw(string text){
 if(text==shown)return;shown=text;canvas.Children.Clear();
 var chars=StringInfo.ParseCombiningCharacters(text);
 if(chars.Length==0)return;
 double f=size;
 bool latin=Regex.IsMatch(text,@"[a-zA-Z]")&&!Regex.IsMatch(text,@"[\u3040-\u30ff\u3400-\u9fff\uac00-\ud7af]");
 double pitch=latin?1.28:1.65;
 double[] gaps=new double[chars.Length];
 for(int j=0;j<chars.Length;j++){
 char letter=text[chars[j]];
 gaps[j]=!latin?1.23:char.IsWhiteSpace(letter)?.42:("ace mnorsuvwxz".Contains(letter)?.75:.94);
 if(latin && j>0 && "gjpqy,;".Contains(text[chars[j-1]]))gaps[j]+=.16;
 }
 double[] xs=new double[chars.Length],ys=new double[chars.Length];
 for(;;){
 double limit=(Height-24)/f-1.23;
 int columns=Math.Max(1,(int)Math.Ceiling(gaps.Sum()/limit));
 double goal=Math.Min(limit,gaps.Sum()/columns);
 int col=0; double y=0;
 for(int j=0;j<chars.Length;j++){
 if(latin && !char.IsWhiteSpace(text[chars[j]]) && j>0 && char.IsWhiteSpace(text[chars[j-1]])){
 double word=0;
 for(int z=j;z<chars.Length&&!char.IsWhiteSpace(text[chars[z]]);z++)word+=gaps[z];
 if(y>0 && (y+word>limit || (col+1<columns && y+word/2>goal))){col++;y=0;}
 }
 if(y+gaps[j]>limit){col++;y=0;}
 xs[j]=col;ys[j]=y;y+=gaps[j];
 }
 if((col+1)*pitch*f<=Width-20 || f<=10)break;
 f--;
 }
 double step=f*1.23;
 if(!latin){int count=(int)Math.Ceiling(chars.Length/Math.Max(1,Math.Floor((Height-24)/step)));int n=(chars.Length+count-1)/count;for(int j=0;j<chars.Length;j++){xs[j]=j/n;ys[j]=(j%n)*1.23;}}
 double top=(Height-step-ys.Max()*f)/2;
 for(int k=0;k<chars.Length;k++){
 string ch=StringInfo.GetNextTextElement(text,chars[k]);
 if(latin && string.IsNullOrWhiteSpace(ch))continue;
 var b=new TextBlock{Text=ch,FontFamily=new FontFamily("Yu Mincho, Yu Gothic UI, Microsoft YaHei UI, Meiryo"),FontSize=f,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,TextAlignment=TextAlignment.Center,Width=step,Height=step,LineHeight=step,LineStackingStrategy=LineStackingStrategy.BlockLineHeight,RenderTransformOrigin=new Point(.5,.5)};
 if("ー―…〜～（）「」『』【】《》〈〉()[]—".Contains(ch))b.RenderTransform=new RotateTransform(90);
 if("、。，．".Contains(ch))b.RenderTransform=new TranslateTransform(f*.52,-f*.53);
 Canvas.SetLeft(b,Width-18-step-xs[k]*f*pitch);Canvas.SetTop(b,top+ys[k]*f);canvas.Children.Add(b);
 }
 canvas.BeginAnimation(OpacityProperty,new DoubleAnimation(.68,.94,TimeSpan.FromMilliseconds(100)));
 }
 async void Tick(){
 if(busy)return;busy=true;
 try{
 if(manager==null)manager=await Read(Manager.RequestAsync());
 var s=manager.GetSessions().FirstOrDefault(x=>x.SourceAppUserModelId.IndexOf("spotify",StringComparison.OrdinalIgnoreCase)>=0);
 if(s==null){key="";Draw("");return;}
 var p=await Read(s.TryGetMediaPropertiesAsync());var t=s.GetTimelineProperties();
 double dur=t.EndTime.TotalSeconds;
 string id=p.Title+"|"+p.Artist+"|"+Math.Round(dur);
 if(id!=key || DateTime.UtcNow>=retry){
 key=id;retry=DateTime.MaxValue;lines=new Line[0];Draw(p.Title??"");
 try{lines=await Search(p.Title,p.Artist,dur);}catch{retry=DateTime.UtcNow.AddSeconds(30);}
 return;
 }
 double pos=t.Position.TotalSeconds+offset/1000.0;
 if(s.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing){
 double age=(DateTimeOffset.Now-t.LastUpdatedTime).TotalSeconds;
 if(age>0 && age<10)pos+=age;
 }
 var row=lines.LastOrDefault(l=>l.time<=pos);
 Draw(row==null?p.Title??"":row.text);
 }catch(Exception e){manager=null;tray.Text="SideLyrics · "+e.GetType().Name; }
 finally{busy=false;}
 }
 [STAThread]static void Main(string[] args){
 http.DefaultRequestHeaders.UserAgent.ParseAdd("SideLyrics/1.0");
 var app=new Application();
 bool fresh;using(var guard=new System.Threading.Mutex(true,@"Local\SideLyricsDesktop",out fresh)){if(fresh)app.Run(new SideLyrics());}
 }
}
