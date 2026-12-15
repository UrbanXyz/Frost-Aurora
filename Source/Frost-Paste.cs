using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;

[assembly:System.Reflection.AssemblyVersion("2.0.2.0")]
[assembly:System.Reflection.AssemblyFileVersion("2.0.2.0")]
[assembly:System.Reflection.AssemblyProduct("Frost Aurora Glass")]
class MemoryBook {
 public class Row {public string code; public int mask;public bool sent;}
 public List<Row> rows=new List<Row>();
 public int[] counts=new int[30],shared=new int[30];
 public int all,dupes,tests;
 public double baseline,error;
 public bool good,enabled;
 public string note="Личные карты сохраняются на этом ПК.";
 public string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FrostAurora","202");
 public const string Url="https://frost-atlas-urbanxyz.primpike1.chatgpt.site/api/aurora";
 public MemoryBook(){Load();}
 public static string Names(int m){return string.Join("  ",Enumerable.Range(0,30).Where(i=>(m&(1<<i))!=0).Select(Engine.Pos));}
 public static bool Valid(int m){return m>0&&m<(1<<30)&&Enumerable.Range(0,30).Count(i=>(m&(1<<i))!=0)==4;}
 public void Load(){
  try{
   Directory.CreateDirectory(root);
   rows.Clear();
   foreach(string path in Directory.GetFiles(root,"*.board").OrderBy(p=>p,StringComparer.Ordinal)){
    int m;string key=Path.GetFileNameWithoutExtension(path);
    if(key.Length==32&&key.All(c=>Uri.IsHexDigit(c))&&int.TryParse(File.ReadAllText(path),out m)&&Valid(m))
     rows.Add(new Row{mask=m,code=key,sent=File.Exists(path+".sent")});
   }
   Refit();
  }catch{note="Не удалось прочитать локальную базу.";}
 }
 public bool Add(int mask){
  if(!Valid(mask))return false;
  try{
   string k=DateTime.UtcNow.Ticks.ToString("x16")+Guid.NewGuid().ToString("N").Substring(0,16);
   string p=Path.Combine(root,k+".board");
   File.WriteAllText(p+".tmp",mask.ToString());File.Move(p+".tmp",p);Load();
   note="Сохранено   "+Names(mask);return true;
  }catch{note="Ошибка записи. Проверь доступ к папке.";return false;}
 }
 public string FileFor(Row r){return Path.Combine(root,r.code+".board");}
 public void Refit(){
  int n=rows.Count,train=n-n/5;
  Array.Clear(counts,0,30);tests=n-train;baseline=error=0;
  for(int j=0;j<train;j++)for(int i=0;i<30;i++)counts[i]+=(rows[j].mask>>i)&1;
  for(int j=train;j<n;j++)for(int i=0;i<30;i++){
   double y=(rows[j].mask>>i)&1;
   baseline+=Math.Pow(y-4.0/30,2);error+=Math.Pow(y-(counts[i]+4.0)/(train+30),2);
  }
  if(tests!=0){baseline/=30*tests;error/=30*tests;}
  for(int j=train;j<n;j++)for(int i=0;i<30;i++)counts[i]+=(rows[j].mask>>i)&1;
  good=n>=50&&error<baseline;if(!good)enabled=false;
 }
 public static string Fetch(string data){
  var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(Url);
  req.Timeout=12000;req.ReadWriteTimeout=12000;req.AllowAutoRedirect=false;req.UserAgent="FrostAurora/2.0.2";
  if(data!=null){
   req.Method="POST";req.ContentType="application/json";byte[] bytes=System.Text.Encoding.UTF8.GetBytes(data);req.ContentLength=bytes.Length;
   using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);
  }
  using(var response=req.GetResponse())using(var rd=new StreamReader(response.GetResponseStream()))return rd.ReadToEnd().Trim();
 }
 public int[] GetShared(){
  int[] v=Fetch(null).Split(',').Select(int.Parse).ToArray();
  if(v.Length!=32||v.Any(x=>x<0||x>v[0])||v.Skip(2).Sum()!=4*v[0])throw new IOException();
  return v;
 }
 public void Publish(Row r,bool revoke){
  string path=FileFor(r)+".sent";
  string key;
  if(!File.Exists(path)){
   if(revoke)throw new IOException();
   File.WriteAllText(path,Guid.NewGuid().ToString("N"));
  }
  key=File.ReadAllText(path);
  if(Fetch("{\"mask\":"+(revoke?0:r.mask)+",\"key\":\""+key+"\"}")!="ok")throw new IOException();
  if(revoke)File.Delete(path);
 }
}

class Engine { public static int Base(int v){return v==0?0:1+(v-1)%4;}
 public static int[] Near=Enumerable.Range(0,30).Select(i=>(i%6>0?1<<(i-1):0)|(i%6<5?1<<(i+1):0)|(i>=6?1<<(i-6):0)|(i<24?1<<(i+6):0)).ToArray();
 public static string Pos(int i){return ""+(char)(65+i%6)+(1+i/6);}
 public int[] counts=new int[30], edge=new int[30];
 int[] both=new int[30];public int total,found,best=-1,open,known,blocked;
 List<int> needs=new List<int>();
 bool priority; public Engine(int[] a,bool plan=true,bool immediate=true){priority=immediate;
  for(int i=0;i<30;i++)if(a[i]!=0){
   open|=1<<i;
   if(Base(a[i])>=3){known|=1<<i;found++;}
   if(a[i]%2==0)needs.Add(Near[i]);else blocked|=Near[i];
  }
  if((known&blocked)!=0||found>4)return;
  Walk(0,4-found,known);
  if(plan){
   Plan();
   if(priority&&best>=0){
    int top=best;
    for(int i=0;i<30;i++)if((open&(1<<i))==0&&counts[i]>counts[top])top=i;
    best=top;expected=-1;worst=0;
   }
  }
 }
 List<int> layouts=new List<int>();
 public double expected=-1; public int worst;
 const double weight=1;

 // Minimize misses. All four prize clicks are unavoidable on every path.
 sealed class Endgame {
  int[,] parts=new int[30,4];
  int[] count,miss,tail,move;
  int unresolved;
  public Endgame(List<int> states,int used){
   int size=1<<states.Count;
   count=new int[size];miss=new int[size];tail=new int[size];move=new int[size];
   for(int s=1;s<size;s++){count[s]=1+count[s&(s-1)];move[s]=-1;}
   for(int j=0;j<states.Count;j++){
    int v=states[j];unresolved|=v&~used;
    for(int i=0;i<30;i++)parts[i,((v>>i)&1)+((v&Near[i])==0?0:2)]|=1<<j;
   }
   Search(size-1);
  }
  void Search(int s){
   if(count[s]<2||move[s]>=0)return;
   int low=int.MaxValue,high=int.MaxValue,hits=-1;
   for(int i=0;i<30;i++){
    if((unresolved&(1<<i))==0)continue;
    int yes=count[s&(parts[i,1]|parts[i,3])];if(yes==0)continue;
    int cost=count[s]-yes,max=0;
    for(int j=0;j<4;j++){
     int g=parts[i,j]&s;if(g==0)continue;
     if(g==s){cost=int.MaxValue;break;}
     Search(g);cost+=miss[g];max=Math.Max(max,tail[g]+1-(j&1));
     if(cost>low)break;
    }
    if(cost==int.MaxValue)continue;
    if(cost<low||(cost==low&&(max<high||(max==high&&yes>hits)))){
     low=cost;high=max;hits=yes;move[s]=i;
    }
   }
   miss[s]=low;tail[s]=high;
  }
  public void Apply(Engine e){
   int s=move.Length-1;
   if(e.best<0||e.counts[e.best]<e.total)e.best=move[s];
   e.expected=4-e.found+(double)miss[s]/e.total;e.worst=4-e.found+tail[s];
  }
 }
 // Look ahead through all compatible boards, without using hidden rewards for decisions.
 static readonly double[] logN=Enumerable.Range(0,27406).Select(x=>x==0?0:x*Math.Log(x,2)).ToArray();
 int[] work,aux;
 int Outcome(int v,int i){return ((v>>i)&1)+((v&Near[i])==0?0:2);}
 int Forecast(int l,int r,int used,int forced,out int worstMiss){
  worstMiss=0;int n=r-l;if(n<2)return 0;
  int pick=forced;
  if(pick<0){
   int union=0;for(int z=l;z<r;z++)union|=work[z];
   double high=double.NegativeInfinity;
   for(int i=0;i<30;i++)if(((union&~used)&(1<<i))!=0){
    int a=0,b=0,c=0;
    for(int z=l;z<r;z++){int g=Outcome(work[z],i);if(g==0)a++;else if(g==1)b++;else if(g==2)c++;}
    int d=n-a-b-c;if(b==n||d==n)continue;
    double score=(b+d==n?100*n:weight*(b+d))-logN[a]-logN[b]-logN[c]-logN[d];
    if(score>high+1e-8){high=score;pick=i;}
   }
  }
  if(pick<0)return 0;
  int[] size=new int[4],offset=new int[4];
  for(int z=l;z<r;z++)size[Outcome(work[z],pick)]++;
  offset[0]=l;for(int j=1;j<4;j++)offset[j]=offset[j-1]+size[j-1];
  for(int z=l;z<r;z++)aux[offset[Outcome(work[z],pick)]++]=work[z];
  Array.Copy(aux,l,work,l,n);
  int cost=size[0]+size[2];
  for(int j=0;j<4;j++)if(size[j]>0){
   int depth;cost+=Forecast(offset[j]-size[j],offset[j],used|(1<<pick),-1,out depth);
   worstMiss=Math.Max(worstMiss,depth+1-(j&1));
  }
  return cost;
 }
 void Plan(){
  if(total==0||found==4)return;
  // Opening selected by comparing whole-board simulations, including long games.
  if(open==0){best=1;return;}
  int peak=-1;
  for(int i=0;i<30;i++)if((open&(1<<i))==0&&counts[i]==total){
   int split=Math.Min(edge[i],total-edge[i]);if(split>peak){peak=split;best=i;}
  }
  if(total==1){expected=worst=4-found;return;}
  if(total<=12){new Endgame(layouts,open).Apply(this);return;}
  if(best>=0)return;
  work=layouts.ToArray();aux=new int[total];double low=double.MaxValue;
  for(int i=0;i<30;i++)if(counts[i]>0&&(open&(1<<i))==0){

   int depth;int cost=Forecast(0,total,open,i,out depth);
   costs[i]=cost;double value=cost;
   if(value<low||(value==low&&counts[i]>counts[best])){low=value;best=i;}
  }
 }




 public int Empirical(int[] freq,int n,out double prediction){
  prediction=0;if(best<0||n==0)return best;
  double[] odds=new double[30],sum=new double[30];
  for(int i=0;i<30;i++)odds[i]=(freq[i]+4.0)/(n-freq[i]+26.0);
  double norm=0;
  foreach(int mask in layouts){
   double w=1;
   for(int i=0;i<30;i++)if((mask&(1<<i))!=0)w*=odds[i];
   norm+=w;
   for(int i=0;i<30;i++)if((mask&(1<<i))!=0)sum[i]+=w;
  }
  int pick=best;double high=double.NegativeInfinity;
  for(int i=0;i<30;i++)if(counts[i]>0&&(open&(1<<i))==0){
   if(counts[best]==total&&i!=best)continue;
   if(priority&&counts[i]!=counts[best])continue; double delta=sum[i]/norm-(double)counts[i]/total;
   double score=-(costs[i]/total)+.6*delta;
   if(total<=12&&i!=best)continue;
   if(open==0)score=delta;
   if(score>high||score==high&&i==best){pick=i;high=score;}
  }
  prediction=sum[pick]/norm;return pick;
 }
 double[] costs=new double[30];

 void Walk(int start,int left,int mask){
  if(left>0){for(int i=start;i<=30-left;i++)if(((open|blocked)&(1<<i))==0)Walk(i+1,left-1,mask|(1<<i));return;}
  foreach(int m in needs)if((mask&m)==0)return;
  total++;layouts.Add(mask);
  for(int i=0;i<30;i++){if((mask&(1<<i))!=0)counts[i]++;if((mask&Near[i])!=0){edge[i]++;if((mask&(1<<i))!=0)both[i]++;}}
 }
 public string Chance(int i){int c=counts[i];return total==0?"—":c==total?"100%":c==0?"0%":Math.Min(99.9,Math.Max(.1,Math.Round(100.0*c/total,1))).ToString("0.#")+"%";}
 public static int[] Demo(){int[] a=new int[30];foreach(int i in new[]{0,4,7,12,18,19,24})a[i]=1;foreach(int i in new[]{22,25})a[i]=2;a[21]=a[26]=4;return a;}
}
class Vision {
 public int[] values=new int[30];public bool[] unsure=new bool[30];public Rectangle[] boxes=new Rectangle[30];
 static int Peak(int[] hist,int pos,int radius){
 int v=0;for(int i=Math.Max(0,pos-radius);i<=Math.Min(hist.Length-1,pos+radius);i++)v=Math.Max(v,hist[i]);return v;}
 static double Axis(int[] h,int n,double pitch,out int at){
 double best=-1;at=0;int width=(int)Math.Round((n-.075)*pitch),r=Math.Max(1,(int)(pitch*.012));
 int[] score=new int[h.Length];int inset=(int)(pitch*.048);
 for(int i=0;i<h.Length;i++)score[i]=Peak(h,i,r);
 for(int x=0;x<=h.Length-width;x++){
 double sum=0;
 for(int j=0;j<n;j++){
 int l=x+(int)Math.Round(j*pitch),u=Math.Min(h.Length-1,x+(int)Math.Round((j+.925)*pitch)-1);
 int v=score[l],w=score[u],vi=score[l+inset],wi=score[u-inset];
 sum+=Math.Max(v,vi*.87)+Math.Max(w,wi*.87)+.3*(Math.Min(v,vi)+Math.Min(w,wi));
 }
 if(sum>best){best=sum;at=x;}
 }return best/n;
 }
 public static Rectangle Locate(Bitmap src){
 double scale=Math.Min(1,1350.0/Math.Max(src.Width,src.Height));int W=(int)(src.Width*scale),H=(int)(src.Height*scale);
 if(W<155||H<130)return Rectangle.Empty;
 using(var b=new Bitmap(W,H,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
 using(var g=Graphics.FromImage(b))g.DrawImage(src,0,0,W,H);
 var d=b.LockBits(new Rectangle(0,0,W,H),System.Drawing.Imaging.ImageLockMode.ReadOnly,b.PixelFormat);
 byte[] bytes=new byte[d.Stride*H];Marshal.Copy(d.Scan0,bytes,0,bytes.Length);b.UnlockBits(d);
 int[] xx=new int[W],yy=new int[H];
 for(int y=1;y<H;y++)for(int x=1;x<W;x++){
 int q=(y*W+x)*4;
 for(int c=0;c<3;c++,q++){int z=bytes[q];xx[x]+=Math.Min(90,Math.Abs(z-bytes[q-4]));yy[y]+=Math.Min(90,Math.Abs(z-bytes[q-4*W]));}}
 double best=0;Rectangle rect=Rectangle.Empty;
 for(double p=27;p<=Math.Min(W/5.925,H/4.925)+.02;p+=.5){
 int x,y;double xs=Axis(xx,6,p,out x),ys=Axis(yy,5,p,out y);
 double sc=xs*ys;
 if(sc>best){best=sc;rect=new Rectangle((int)Math.Round(x/scale),(int)Math.Round(y/scale),(int)Math.Round(5.925*p/scale),(int)Math.Round(4.925*p/scale));}
 }
 if(Math.Abs((double)W/H-1.203)<.012&&rect.Width<src.Width*.8)rect=new Rectangle(0,0,src.Width,src.Height);
 return Rectangle.Intersect(rect,new Rectangle(Point.Empty,src.Size));}
 }
 public Vision(Bitmap b,Rectangle field){
 double sx=field.Width/5.925,sy=field.Height/4.925;
 for(int i=0;i<30;i++){
 int cx=(int)Math.Round(field.Left+(i%6+.4625)*sx),cy=(int)Math.Round(field.Top+(i/6+.4625)*sy);
 boxes[i]=Rectangle.Intersect(new Rectangle(cx-(int)(sx*.46),cy-(int)(sy*.46),(int)(sx*.92),(int)(sy*.92)),new Rectangle(Point.Empty,b.Size));
 int ruby=0,amber=0,red=0,grey=0,blue=0,gold=0,samples=0;
 for(int side=0;side<4;side++)for(int t=-34;t<=34;t+=2){
 int strongestA=0,strongestR=0,strongestG=0;
 for(int dd=0;dd<=22;dd++){
 double dist=dd<15?.495-dd*.005:.365-(dd-15)*.01;
 int x=cx+(int)Math.Round(sx*(side<2?dist*(side==0?-1:1):t*.01)),y=cy+(int)Math.Round(sy*(side>=2?dist*(side==2?-1:1):t*.01));
 if(x<0||y<0||x>=b.Width||y>=b.Height)continue;
 Color c=b.GetPixel(x,y);int R=c.R,G=c.G,B=c.B;
 if(dd<15){
 if(R>142&&G>82&&R>G*1.08&&G>B*1.10&&G-B>14)strongestA=Math.Max(strongestA,R-B);
 if(R>165&&R-G>51&&R-B>35&&G<B+20)strongestR=Math.Max(strongestR,R-G);
 if(R>105&&Math.Abs(B-R)<27&&Math.Abs(G-R)<22)strongestG=1;
 }else{
 samples++;if(R-G>30&&R-B>23&&B+12>=G)ruby++;if(B-R>15&&B-G>10&&B>R*1.19)blue++;
 if(R>G*1.20&&G>B*1.23&&G-B>12&&R-B>38)gold++;
 }}
 if(strongestA>42&&strongestA>strongestR)amber++;
 else if(strongestR>50)red++;else grey+=strongestG;
 }
 double cool=(double)blue/Math.Max(1,samples),warm=(double)gold/Math.Max(1,samples);
 bool closed=cool>.47&&red<32&&amber<32, rim=amber>=24&&amber>red&&amber>grey,star=warm>.45;
 bool rare=!star&&ruby>samples*.43;bool redLine=!rim&&red>=25&&red>grey;values[i]=closed?0:(star?3:1)+(rim?1:0)+(redLine?4:0)+(rare?8:0);
 unsure[i]=closed?cool<.65||amber+red>12:Math.Max(grey,Math.Max(amber,red))<35||Math.Abs(warm-.45)<.16||cool>.30||amber>14&&red>14;
 }}
}



class Tile:Button {
 public Bitmap thumb;public Rectangle crop;public bool near=false;public double chance=0;public int value=0; public bool pick,off=false,hot,down;public string kind="";
 public Tile(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;TabStop=true;BackColor=Frost.C(0x0b1423);}
 protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hot=down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
 bool cell=kind=="cell",gold=value>=3||kind=="support",accent=pick||kind=="scan",head=kind=="head";
 int top=accent?0x9ed6ff:gold?0x624629:off?0x131f31:cell?0x243b59:0x1a2c43;
 int bottom=accent?0x62b0ff:gold?0x362b24:off?0x101c2c:cell?0x192c46:0x15253a;
 int line=accent?0xa9fff4:gold?0x976837:off?0x203147:cell?0x355170:0x2a405a;
 if(cell&&!off&&!pick&&chance>=.2){top=chance>=.5?0x13796c:0x155266;bottom=0x143348;line=0x2a867f;}bool hover=Enabled&&(hot||Focused&&ShowFocusCues);
 if(!head||hover)Frost.Box(g,1,1,Width-3,Height-3,cell?10:9,top,bottom,near?0xffdb91:hover?0x92eadd:line);
 if(hover||down)using(var p=Frost.Round(1,1,Width-3,Height-3,10))using(var br=new SolidBrush(Color.FromArgb(down?40:18,down?Color.Black:Color.White)))g.FillPath(br,p);
 if(value==2||value==4)using(var p=Frost.Round(2,2,Width-5,Height-5,9))using(var pen=new Pen(Frost.C(0xffbf55),2)){pen.DashPattern=new float[]{4,2};g.DrawPath(pen,p);}
 int x=Width/2,y=Height/2+(down?1:0);
 int fg=!Enabled?0x62748d:accent?0x082836:off?0x647d98:kind=="live"?0x87bbff:kind=="support"?0xffd487:0xe6f1ff;
 if(thumb!=null){g.DrawImage(thumb,new Rectangle(15,4,60,60),crop,GraphicsUnit.Pixel);Frost.T(g,Text,x,74,13,kind=="support"?0xffd183:0xd9f4ff,true,true);return;}if(cell&&value>0){Frost.Prize(g,x,y,gold,1);return;}
 if(cell&&!off){using(var p=new Pen(Frost.C(pick?0x167568:0x65d4d7),2.6f)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,11,43,11+(float)chance*40,43);}y-=2;}
 if(kind=="scan"||kind=="paste"){
 using(var pen=new Pen(Frost.C(fg),1.7f)){int h=kind=="scan"?26:22;
 if(kind=="scan"){for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)g.DrawLines(pen,new[]{new Point(h+3*i,y+8*j),new Point(h+8*i,y+8*j),new Point(h+8*i,y+3*j)});g.DrawLine(pen,h-6,y,h+6,y);}
 else{g.DrawRectangle(pen,h-6,y-6,12,14);g.FillRectangle(Brushes.LightBlue,h-3,y-9,6,5);}}
 x+=12;}
 if(kind=="live"||kind=="idle"){using(var br=new SolidBrush(Frost.C(kind=="live"?0x61efd3:0x8195af)))g.FillEllipse(br,13,y-4,8,8);x+=7;}
 Frost.T(g,Text,x,y,head?18:cell?15:13,fg,true,!head);
 }
}
class Frost:Form{
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 public static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
 public static GraphicsPath Round(int x,int y,int w,int h,int r){
 var p=new GraphicsPath();int d=r*2;p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;}
 public static void Box(Graphics g,int x,int y,int w,int h,int r,int a,int b,int edge){
 using(var p=Round(x,y,w,h,r))using(var br=new LinearGradientBrush(new Rectangle(x,y,w,h),C(a),C(b),90f))using(var pen=new Pen(C(edge))){g.FillPath(br,p);g.DrawPath(pen,p);}}
 public static void T(Graphics g,string s,int x,int y,float size,int color,bool center=false,bool bold=false){
 using(var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))using(var br=new SolidBrush(C(color)))using(var sf=new StringFormat()){sf.Alignment=center?StringAlignment.Center:StringAlignment.Near;sf.LineAlignment=StringAlignment.Center;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;g.DrawString(s,font,br,x,y,sf);}}
 public static void Prize(Graphics g,int x,int y,bool gold,float scale){
 var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
 if(gold){
 for(int i=0;i<8;i++){double t=i*Math.PI/4;float r=i%2==0?15:10;
 using(var br=new SolidBrush(C(i%2==0?0xffe6a1:0xffae35)))g.FillPolygon(br,new[]{new PointF(0,0),new PointF((float)Math.Cos(t)*r,(float)Math.Sin(t)*r),new PointF((float)Math.Cos(t+Math.PI/8)*5,(float)Math.Sin(t+Math.PI/8)*5)});
 using(var br=new SolidBrush(C(i%2==0?0xffc14c:0xffdb73)))g.FillPolygon(br,new[]{new PointF(0,0),new PointF((float)Math.Cos(t)*r,(float)Math.Sin(t)*r),new PointF((float)Math.Cos(t-Math.PI/8)*5,(float)Math.Sin(t-Math.PI/8)*5)});}
 g.FillEllipse(Brushes.Cornsilk,-3,-3,6,6);
 }else{using(var p=new Pen(C(0x839bb7),2)){g.DrawEllipse(p,-9,-9,18,18);g.DrawLines(p,new[]{new Point(-4,0),new Point(-1,3),new Point(5,-3)});}}
 g.Restore(state);}
 const int Ink=0xf5f5f8,Muted=0xaaaab8,Mint=0xbcb4ff,Violet=0xb9b8cb,Gold=0xffcc79,Dark=0x101014
;
 class Run {
 public List<int[]> boards=new List<int[]>{new int[30]};
 public List<string> names=new List<string>{"Начало карты"};
 public int step,mask;
 public int[] A {get{return boards[step];}}
 public void Add(int[] board,string title){
 if(board.SequenceEqual(A))return;
 boards.RemoveRange(step+1,boards.Count-step-1);names.RemoveRange(step+1,names.Count-step-1);
 boards.Add(board);names.Add(title);step++;
 }
 }
 Run live=new Run(),game=new Run();
 Run Current{get{return training?game:live;}}
 int[] a{get{return Current.A;}}
 Engine result;bool training,log,small,moving,flakes=false;
 int hover=-1,page=0,tick,focus=-1;
 Random rng=new Random();Point drag;
 Bitmap art;Timer clock=new Timer();
 string status="";
 string save=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FrostGrid-Paste.state");
 Dictionary<string,Action> actions=new Dictionary<string,Action>();
 List<Rectangle> spots=new List<Rectangle>();List<string> keys=new List<string>();
 string over="";string[] labels={"Убрать отметку","Другая","Другая + рамка","Особая","Особая + рамка"};
 void Hit(string id,Rectangle r,Action fn){spots.Add(r);keys.Add(id);actions[id]=fn;}
void Btn(Graphics g,string id,string label,int x,int y,int w,int h,Action fn,int style=0,bool enable=true){
 bool hot=over==id&&enable,main=style==1&&enable;
 int fill=main?(hot?0xd4d3ff:Mint):hot?0x34343f:enable?0x24242c:0x17171e;
 Box(g,x,y,w,h,Math.Min(11,h/2),fill,fill,main?fill:hot?0x50505f:0x303039);
 T(g,label,x+w/2,y+h/2,14,!enable?0x757580:main?0x191731:style==3?Gold:Ink,true,main);
 if(enable)Hit(id,new Rectangle(x,y,w,h),fn);
}
public static void Logo(Graphics g,int x,int y,int size){
 var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/100f,size/100f);g.SmoothingMode=SmoothingMode.AntiAlias;
 Box(g,2,2,96,96,26,0xd8d6ff,0x9387ff,0xc0b7ff);
 for(int j=0;j<3;j++)Box(g,18+j%2*37,18+j/2*37,27,27,8,0x252044,0x161429,0x221f41);
 using(var p=new GraphicsPath()){
 p.AddBezier(69,50,73,64,74,65,88,69);p.AddBezier(88,69,74,73,73,74,69,88);p.AddBezier(69,88,65,74,64,73,50,69);p.AddBezier(50,69,64,65,65,64,69,50);g.FillPath(Brushes.White,p);}
 g.Restore(state);
}
void Scene(){art=new Bitmap(980,670);using(var g=Graphics.FromImage(art))g.Clear(C(Dark));}
bool clean=true,settings,plan;
int[] after=new int[5],ways=new int[5];
static void Rule(Graphics g,int x,int y,int w){using(var p=new Pen(C(0x303038)))g.DrawLine(p,x,y,x+w,y);}
void Toggle(Graphics g,string id,string label,int x,int y,bool on,Action fn){
 T(g,label,x,y,14,over==id?Ink:Muted);
 int c=on?Mint:0x41414b;Box(g,x+63,y-10,35,20,10,c,c,c);
 using(var b=new SolidBrush(C(on?0x1a1930:Ink)))g.FillEllipse(b,x+66+(on?15:0),y-7,14,14);
 Hit(id,new Rectangle(x,y-16,101,32),fn);
}
void Options(Graphics g){
 int w=small?598:980,x=w-308;
 using(var b=new SolidBrush(Color.FromArgb(130,3,3,8)))g.FillRectangle(b,0,0,w,670);
 Hit("dismiss",new Rectangle(0,0,w,670),()=>settings=false);
 Box(g,x,61,286,297,18,0x202027,0x1b1b22,0x42424f);
 T(g,"Настройки",x+18,90,19,Ink,false,true);
 Btn(g,"exitmenu","×",x+235,74,32,32,()=>settings=false);
 Btn(g,"pin",TopMost?"Открепить окно":"Поверх других окон",x+17,120,252,38,()=>TopMost=!TopMost,TopMost?1:0);
 Btn(g,"size2",small?"Развернуть    F3":"Компактное окно    F3",x+17,166,252,38,()=>{settings=false;lab=false;ResizeMode();});
 Btn(g,"help","Как пользоваться",x+17,212,252,38,()=>{settings=false;Help();});
 Btn(g,"gift","Поддержать",x+17,258,252,38,()=>{settings=false;Support();});
 T(g,"2.0.2    /    powered UmbraXyz",x+143,326,13,Muted,true);
}


void Symbol(Graphics g,int j,int x,int y,bool on){
 using(var p=new Pen(C(on?Mint:Muted),1.6f)){
 p.StartCap=p.EndCap=LineCap.Round;
 if(j==0){g.DrawEllipse(p,x-8,y-8,16,16);g.DrawArc(p,x-4,y-4,8,8,0,265);g.DrawLine(p,x,y,x+6,y-6);}
 if(j==1){g.DrawPolygon(p,new[]{new Point(x-9,y-2),new Point(x,y-7),new Point(x+9,y-2),new Point(x,y+3)});g.DrawArc(p,x-6,y-1,12,8,0,180);g.DrawLine(p,x+9,y-2,x+9,y+3);}
 if(j==2){p.Width=3;g.DrawLine(p,x-6,y+6,x-6,y);g.DrawLine(p,x,y+6,x,y-6);g.DrawLine(p,x+6,y+6,x+6,y-3);}
 }}
void Explain(Graphics g,int i){
 int v=Engine.Base(a[i]);
 string desc;
 if(result.total==0)desc="Проверь отметки на поле";
 else if(v!=0)desc=v%2==0?"Золотая рамка   ·   рядом есть особая награда":"Среди соседей нет особой награды";
 else if(result.found==4)desc="Все четыре награды уже найдены";
 else if(result.counts[i]==0){
 var blockedBy=Enumerable.Range(0,30).Where(j=>(Engine.Near[i]&(1<<j))!=0&&a[j]%2==1).Select(Engine.Pos).ToArray();
 desc=blockedBy.Length==0?"Нет ни в одном допустимом раскладе":"Приз исключён по рамке   "+string.Join("  ·  ",blockedBy);
 }
 else if(result.counts[i]==result.total)desc="Особая награда во всех раскладах";
 else desc="Особая в "+result.counts[i]+" из "+result.total+"   ·   золотая рамка в "+result.edge[i]+" из "+result.total;
 T(g,Engine.Pos(i),56,568,15,Mint,true,true);T(g,desc,85,568,14,Ink);
}


void Header(Graphics g){
 g.DrawImageUnscaled(art,0,0);
 Logo(g,21,15,37);
 if(!small){T(g,"Frost Aurora",68,32,20,Ink,false,true);T(g,"2.0.2",202,34,13,Muted);}
 Rule(g,0,66,980);
 int active=lab?2:training?1:0;
 for(int j=0;j<3;j++){
 int z=j,x=(small?65:276)+j*(small?133:152),w=small?126:140;
 if(j==active||over=="tab"+j)Box(g,x,14,w,38,11,j==active?0x292739:0x1a1a21,j==active?0x292739:0x1a1a21,j==active?0x343147:0x1a1a21);
 Symbol(g,j,x+(j==0?32:small?16:21),33,active==j);
 T(g,new[]{"Радар","Тренировка","Аналитика"}[j],x+w/2+12,33,14,j==active?Mint:Ink,true,j==active);
 Hit("tab"+j,new Rectangle(x,12,w,43),()=>{plan=false;
 if(z==2){if(small)ResizeMode();lab=true;log=false;focus=-1;book.Load();Invalidate();return;}
 lab=false;if(training!=(z==1))Switch();else {log=false;focus=-1;Change();}});
 }
 int end=small?576:956;
 if(!lab)Btn(g,"size",small?"↗":"↙",end-86,15,38,36,ResizeMode);
 Btn(g,"menu","•••",end-39,15,39,36,()=>settings=true);
 if(lab){
 T(g,"Аналитика",22,101,24,Ink,false,true);
 Btn(g,"personal","Мои карты",597,82,172,36,()=>{community=false;book.Load();},community?0:1);
 Btn(g,"global","Сообщество",779,82,175,36,()=>{community=true;Online(null,false);},community?1:0);return;}
 T(g,training?"Тренировка":"Снежный радар",21,100,23,Ink,false,true);
 if(!training)Toggle(g,"clean","Фокус",474,101,clean,()=>clean=!clean);
 if(!small){
 Btn(g,"history",log?"К полю":"История  ·  "+Current.step,597,82,151,36,()=>{log=!log;plan=false;focus=-1;page=Current.step/8;},log?1:0);
 Btn(g,"new",training?"Новая тренировка":"＋   Новая карта",758,82,197,36,ResetBoard);}
 else Btn(g,"new","＋   Новая",337,82,115,36,ResetBoard);
}


 MemoryBook book=new MemoryBook();
 bool lab,community,syncing,loaded,example;
 int browse;
 string online="Обнови данные для просмотра.";
 int mathPick,learnPick;
 double learned;
 void UpdateModel(){
  mathPick=learnPick=result.best;learned=0;
  if(training||mathPick<0)return;
  learnPick=result.Empirical(book.counts,book.rows.Count,out learned);
  if(book.enabled&&book.good&&result.total>12)result.best=learnPick;
 }
 void CaptureBoard(){
  if(example||training||result.total!=1||result.found!=4)return;
  book.Load();
  int m=result.known;
  if(book.rows.Any(r=>r.mask==m)){
   book.note="Такой расклад уже есть. Повтор можно записать вручную.";return;
  }
  book.Add(m);browse=0;
 }
 void Online(MemoryBook.Row row,bool revoke){
  if(syncing)return;
  if(row!=null&&!revoke&&MessageBox.Show(this,"Отправить позиции "+MemoryBook.Names(row.mask)+" и случайный код записи в общую базу Frost Atlas? Скриншот и данные профиля не отправляются.","Поделиться картой",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
  syncing=true;online="Обновление…";Invalidate();
  var bg=new System.ComponentModel.BackgroundWorker();
  bg.DoWork+=(s,e)=>{if(row!=null)book.Publish(row,revoke);e.Result=book.GetShared();};
  bg.RunWorkerCompleted+=(s,e)=>{
   syncing=false;bg.Dispose();if(IsDisposed)return;book.Load();
   if(e.Error!=null)online="Связь прервана. Попробуй ещё раз.";
   else{var v=(int[])e.Result;book.all=v[0];book.dupes=v[1];book.shared=v.Skip(2).ToArray();loaded=true;online="Обновлено в "+DateTime.Now.ToString("HH:mm");}
   Invalidate();
  };
  bg.RunWorkerAsync();
 }
 void Analysis(Graphics g){
  var rows=book.rows;int n=community?book.all:rows.Count;int[] freq=community?book.shared:book.counts;
  Glass(g,21,136,555,456,24,32);
  T(g,"Карта частот",43,168,22,Ink,false,true);
  T(g,community?"Все участники":"На этом ПК",480,169,14,Mint,true,true);
  for(int j=0;j<6;j++)T(g,""+(char)(65+j),100+84*j,208,14,Muted,true,true);
  int max=freq.Max(),min=freq.Min();
  for(int i=0;i<30;i++){
   int x=62+i%6*84,y=226+i/6*63;
   double v=max==min?0:(freq[i]-min)/(double)(max-min);
   if(i%6==0)T(g,""+(1+i/6),42,y+27,14,Muted,true,true);
   int top=(0x24242f+(int)(74*v)*65536+(int)(59*v)*256+(int)(138*v));
   Box(g,x,y,76,55,12,top,top,0x41414d);
   T(g,n==0?"—":(freq[i]*100.0/n).ToString("0.#")+"%",x+38,y+19,16,Ink,true,true);
   if(n!=0)T(g,freq[i]+" / "+n,x+38,y+39,12,0xdbe6ff,true);
  }
  T(g,n==0?"Здесь появятся частоты четырёх особых наград.":"Ярче отмечены клетки, где награда встречалась чаще.",44,563,14,Muted);
  Glass(g,596,136,360,512,24,32);
  T(g,community?"Общая база":"Личная база",619,169,21,Ink,false,true);
  T(g,n.ToString("N0"),619,218,36,Ink,false,true);T(g,"карт",619,249,14,Muted);
  T(g,(community?book.dupes:n-rows.Select(r=>r.mask).Distinct().Count()).ToString("N0"),793,218,36,Mint,false,true);T(g,"повторов",793,249,14,Muted);
  if(!community){
   T(g,"Сравнение моделей",619,291,17,Ink,false,true);
   T(g,"Ошибка прогноза до первого хода",619,319,14,Muted);
   T(g,"Математика",619,352,15,Ink);T(g,book.tests>0?book.baseline.ToString("0.0000"):"—",883,352,16,Ink,true,true);
   T(g,"По истории",619,382,15,Ink);T(g,book.tests>0?book.error.ToString("0.0000"):"—",883,382,16,Mint,true,true);
   T(g,book.tests>0?"Проверено на последних "+book.tests+" картах.":"Для сравнения нужно хотя бы 5 карт.",619,414,14,Muted);
   T(g,"Меньшая ошибка лучше.",619,435,14,Muted);
   Btn(g,"model",book.good?(book.enabled?"История включена":"Использовать историю"):n<50?"Обучение   "+n+" / 50":"Математика точнее или равна",618,458,316,41,()=>{book.enabled=!book.enabled;Change();},book.enabled?1:0,book.good);
   T(g,"История доступна от 50 карт, если",619,525,14,Muted);
   T(g,"ошибка ниже базовой. Результат",619,545,14,Muted);
   T(g,"на новых полях может отличаться.",619,565,14,Muted);
   Btn(g,"manage","Управление картами",618,586,316,42,()=>{community=true;},2);
   T(g,book.note,26,626,14,Muted);
  }else{
   T(g,online,619,284,14,Muted);
   T(g,"Мои записи",619,334,18,Ink,false,true);
   T(g,"Передача только по твоему выбору.",619,363,14,Muted);
   if(rows.Count>0){
    browse=Math.Min(browse,rows.Count-1);var row=rows[rows.Count-1-browse];
    T(g,MemoryBook.Names(row.mask),776,405,21,Ink,true,true);
    Btn(g,"older","‹",618,429,50,37,()=>browse++,0,browse<rows.Count-1&&!syncing);
    T(g,(rows.Count-browse)+" из "+rows.Count,776,447,14,Muted,true);
    Btn(g,"later","›",884,429,50,37,()=>browse--,0,browse>0&&!syncing);
    Btn(g,"send",row.sent?"Отозвать отправку":"Поделиться этой картой",618,487,316,43,()=>Online(row,row.sent),1,!syncing);
    Btn(g,"remove","Удалить с этого ПК",618,540,316,40,()=>{
     if(MessageBox.Show(this,"Удалить выбранную запись?","Личная база",MessageBoxButtons.YesNo)==DialogResult.Yes){
      try{File.Delete(book.FileFor(row));book.Load();Change();}catch{book.note="Не удалось удалить запись.";}
     }},0,!row.sent&&!syncing);
    if(row.sent)T(g,"Перед удалением отзови отправку.",619,603,14,Muted);
   }else T(g,"Ещё нет личных записей.",619,408,15,Muted);
   Btn(g,"refresh","Обновить",22,605,132,43,()=>Online(null,false),1,!syncing);
   T(g,loaded?"Данные участников не влияют на личные советы.":"Показаны только загруженные данные.",170,626,14,Muted);
  }
 }
void Branches(){
 int i=result.best;if(i<0)return;plan=true;
 for(int j=1;j<=4;j++){var copy=(int[])a.Clone();copy[i]=j;var e=new Engine(copy,true,immediate);
 ways[j]=e.total;int next=e.best;double p;
 if(next>=0&&book.enabled&&book.good&&e.total>12)next=e.Empirical(book.counts,book.rows.Count,out p);
 after[j]=next;}
}
void Advice(Graphics g,int k){
 if(plan){
 T(g,"После хода "+Engine.Pos(k),616,168,21,Ink,false,true);
 T(g,"Выбери результат, чтобы записать ход",616,202,14,Muted);
 for(int j=1;j<=4;j++){int n=j,y=228+(j-1)*76;
 bool ok=ways[j]>0;
 Box(g,616,y,320,66,12,over=="path"+j?0x30303b:0x22222b,0x202028,0x30303a);
 T(g,j>2?"Особая награда":"Другая награда",630,y+21,15,ok?Ink:Muted,false,true);
 T(g,j%2==0?"Золотая рамка":"Без золотой рамки",630,y+44,13,ok&&j%2==0?Gold:Muted);
 T(g,!ok?"Исключено":after[j]<0?"Финиш":"→  "+Engine.Pos(after[j]),883,y+33,ok?16:13,ok?Mint:Muted,true,ok);
 if(ok)Hit("path"+j,new Rectangle(616,y,320,66),()=>Mark(k,n));}
 T(g,book.rows.Count==0?"Прогноз зависит от рамки и награды":"Расчёт   "+Engine.Pos(mathPick)+"     По истории   "+Engine.Pos(learnPick),776,557,14,Muted,true);
 Btn(g,"backplan","К подсказке",616,586,320,42,()=>plan=false);return;}
 bool sure=result.counts[k]==result.total;
 int[] alt=Enumerable.Range(0,30).Where(j=>a[j]==0&&j!=k&&result.counts[j]>0).OrderByDescending(j=>result.counts[j]).ToArray();
 int same=alt.Count(n=>result.counts[n]==result.counts[k]);
 T(g,"Следующий ход",617,166,19,Ink,false,true);
 T(g,book.enabled&&book.good&&result.total>12?"С историей":"",881,166,13,Mint,true);
 Box(g,616,195,320,118,16,0x312d49,0x242336,0x403b58);
 T(g,Engine.Pos(k),670,244,45,Ink,true,true);
 T(g,result.Chance(k),836,244,36,Mint,true,true);
 int len=(int)Math.Round(280.0*result.counts[k]/result.total);
 Box(g,636,285,280,6,3,0x49465d,0x49465d,0x49465d);
 if(len>0)Box(g,636,285,Math.Max(6,len),6,3,Mint,Mint,Mint);
 T(g,sure?"Приз во всех раскладах":result.counts[k].ToString("N0")+" из "+result.total.ToString("N0")+" раскладов",617,342,17,Ink,false,true);
 string reason=sure?"При верных отметках на поле":!immediate?"Учитываем ходы до конца партии":same==0?"Самый высокий шанс на поле":same==1?"Такой же шанс у "+Engine.Pos(alt[0]):"Одинаковый шанс у "+(same+1)+" клеток";
 T(g,reason,617,368,14,Muted);
 Rule(g,617,394,318);
 T(g,"Другие варианты",617,421,15,Ink,false,true);
 if(alt.Length==0)T(g,"Осталась одна клетка",617,465,14,Muted);
 int idx=0;
 foreach(int n in alt.Take(3)){
 int yy=456+idx++*36;
 if(hover==n)Box(g,610,yy-16,330,32,8,0x292931,0x292931,0x292931);
 T(g,Engine.Pos(n),617,yy,15,Ink,false,true);
 int color=result.counts[n]==result.counts[k]?Mint:0x86859c;
 Box(g,666,yy-2,185,4,2,0x35353f,0x35353f,0x35353f);
 Box(g,666,yy-2,Math.Max(4,(int)(185.0*result.counts[n]/result.total)),4,2,color,color,color);
 T(g,result.Chance(n),901,yy,14,Ink,true,true);
 Hit("cell"+n,new Rectangle(610,yy-16,330,32),()=>Play(n));}
 if(result.expected>=0)T(g,"До финиша в среднем "+result.expected.ToString("0.##")+" х.   ·   до "+result.worst+" х.",617,562,13,Muted);
 Btn(g,"plan","План на два хода    →",616,586,320,42,Branches);
}


 bool hints=false;
 int inspect=-1,record=31,finished=0;
 int[] items=new int[30],qty=new int[30],rank=new int[30],rim=new int[30];
 string[] namesLoot={"Жетоны","Шоколадный рожок","Бутылка","Банка","Подарок","Ящик","Снежинка"};
 static int[] palette={0xabc0db,0xfd526e,0xffb33e};
 void Deal(){
 game=new Run();inspect=-1;hints=false;
 int[] order=Enumerable.Range(0,30).OrderBy(n=>rng.Next()).ToArray();
 for(int n=0;n<30;n++){int i=order[n];rank[i]=n<4?2:n<11?1:0;
 if(n<4)game.mask|=1<<i;
 items[i]=n<4?5:n<11?(n%2==0?4:6):rng.Next(4);
 qty[i]=items[i]==0?3*(1+rng.Next(3)):items[i]==5?1+rng.Next(3):1;}
 for(int j=0;j<30;j++)rim[j]=Enumerable.Range(0,30).Where(n=>(Engine.Near[j]&(1<<n))!=0).Max(n=>rank[n]);
 }
 void TrainingMove(int i){
 if(a[i]!=0||result.found==4){inspect=i;log=false;Invalidate();return;}
 int[] v=(int[])a.Clone();v[i]=1+(rank[i]==2?2:0)+(rim[i]==2?1:0);
 game.Add(v,Engine.Pos(i)+"    "+namesLoot[items[i]]);Change();log=false;inspect=i;
 if(result.found==4&&game.step==game.boards.Count-1&&!counted){counted=true;finished++;record=Math.Min(record,a.Count(n=>n!=0));}
 }
 bool counted;
 static void Glass(Graphics g,int x,int y,int w,int h,int radius,int alpha){
 if(h>200){Box(g,x,y,w,h,19,0x1a1a21,0x191920,0x2d2d36);return;}
using(var path=Round(x,y,w,h,radius))
 using(var b=new LinearGradientBrush(new Rectangle(x,y,w,h),Color.FromArgb(alpha*2/3,217,225,249),Color.FromArgb(alpha/3,177,188,220),70f))
 using(var line=new Pen(Color.FromArgb(27,221,240,255))){g.FillPath(b,path);g.DrawPath(line,path);}
 }
 static void Orb(Graphics g,int x,int y,int w,int h,int hi,int low){
 using(var p=new GraphicsPath()){p.AddEllipse(x,y,w,h);using(var b=new PathGradientBrush(p)){b.CenterColor=C(hi);b.SurroundColors=new[]{C(low)};b.CenterPoint=new PointF(x+w*.33f,y+h*.23f);g.FillPath(b,p);}}}
 static void Poly(Graphics g,int color,params int[] pts){
 var a=new Point[pts.Length/2];for(int i=0;i<a.Length;i++)a[i]=new Point(pts[2*i],pts[2*i+1]);using(var b=new SolidBrush(C(color)))g.FillPolygon(b,a);}
 static void Line(Graphics g,int col,float size,params int[] pts){
 var a=new Point[pts.Length/2];for(int i=0;i<a.Length;i++)a[i]=new Point(pts[2*i],pts[2*i+1]);using(var p=new Pen(C(col),size)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;g.DrawLines(p,a);}}
 static void IconArt(Graphics g,int id,int x,int y,float scale){
 var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
 if(id>=0)using(var b=new SolidBrush(Color.FromArgb(65,0,0,0)))g.FillEllipse(b,-18,15,37,6);
 switch(id){
 case -1:
 T(g,"?",0,-2,44,0xaab8eb,true,true);break;
 case -2:
 for(int n=0;n<5;n++){g.RotateTransform(72);Poly(g,0xb5c4ff,0,-22,5,-6,0,1);Poly(g,0x8293d1,0,-22,-5,-6,0,1);Poly(g,0x7384c1,0,0,5,-6,8,-2);}break;
 case -3:
 for(int j=0;j<3;j++)Poly(g,0x9eaee6,0,-19+j*9,-11-j*4,-5+j*10,11+j*4,-5+j*10);
 Line(g,0x9eaee6,4,0,10,0,18);Prize(g,0,-19,true,.31f);break;
 case -4:
 g.RotateTransform(-24);Line(g,0xb4c2ed,2,-4,-15,-4,-20,4,-20,4,-15);
 Orb(g,-16,-14,32,32,0xc0cef9,0x6577b4);Line(g,0x4b5c9b,4,-13,0,-8,-3,-3,2,2,-3,7,2,13,-1);
 Orb(g,-10,-10,6,6,0xffffff,0xb2c5ef);break;
 case 0:
 Orb(g,-19,-19,38,39,0xffeca3,0x925719);Orb(g,-17,-18,34,34,0xfffee0,0xefa723);
 g.RotateTransform(40);using(var pen=new Pen(C(0x85602c),3)){g.DrawEllipse(pen,-4,-12,8,11);g.DrawEllipse(pen,-4,1,8,11);}Line(g,0x9c6d27,3,0,-5,0,5);break;
 case 1:
 Poly(g,0xd78a37,-12,-1,12,-1,0,22);Poly(g,0xffcc79,-10,1,0,21,0,1);
 Line(g,0xab5724,1,-7,7,4,1,-5,10,6,4);for(int i=0;i<4;i++){int w=14-i*3;Orb(g,-w+i%2*2,-8-i*4,2*w,10,0xe29d6e,0x55231b);}break;
 case 2:
 g.RotateTransform(-24);Box(g,-4,-21,8,19,3,0xf2595d,0x921b37,0x56172a);Box(g,-9,-8,18,28,5,0xfd5266,0x720826,0x440c29);
 Box(g,-5,-22,10,5,2,0xecf1ff,0x759cc4,0x8198ba);Box(g,-8,-1,16,14,2,0x33515a,0x192233,0x151f2c);Prize(g,0,6,true,.36f);Line(g,0xff9a9b,1,-5,-5,-5,-2);break;
 case 3:
 g.RotateTransform(9);Box(g,-13,-16,26,34,5,0xc58244,0x6a3719,0x432619);Box(g,-14,-19,28,8,3,0x596275,0x191c29,0x181924);
 Box(g,-12,-7,24,19,2,0x3c4657,0x171d24,0x211c13);T(g,"FROST",0,2,6,0xfff5e1,true,true);break;
 case 4:
 Box(g,-17,-8,34,25,4,0x41cdaa,0x08605d,0x15353f);Box(g,-19,-12,38,10,3,0x8be4c1,0x259c81,0x155f51);
 Line(g,0xffce68,6,0,-11,0,16);using(var p=new Pen(C(0xffda83),3)){g.DrawEllipse(p,-12,-19,12,8);g.DrawEllipse(p,0,-19,12,8);}break;
 case 5:
 Poly(g,0x111726,-20,-12,11,-11,21,-16,21,9,13,16,-20,13);
 Poly(g,0x8294aa,-20,-12,-9,-18,21,-16,11,-10);
 Poly(g,0x354153,12,-10,21,-16,21,9,12,16);
 Box(g,-20,-11,33,27,3,0x485268,0x18202d,0x091321);
 foreach(int n in new[]{-15,8}){Line(g,0xb77939,3,n,14,n,-10,n+9,-16);Line(g,0xffdf96,1,n-1,-9,n-1,12);}
 Line(g,0x838c99,2,14,-6,19,8);Line(g,0x838c99,2,19,-10,14,11);T(g,"SZ",-3,4,12,0xffc676,true,true);break;
 case 6:
 Orb(g,-17,-17,34,34,0xffffff,0x739cdf);
 for(int j=0;j<6;j++){g.RotateTransform(60);Line(g,0xe8ffff,2,0,0,0,-20);Line(g,0xd2feff,2,-5,-15,0,-10,5,-15);}break;}
 g.Restore(state);
 }
 void Card(Graphics g,int i,int x,int y){
 bool shown=a[i]!=0||result.found==4;
 int r=rank[i],edge=rim[i];bool nearby=inspect>=0&&(Engine.Near[inspect]&(1<<i))!=0;
 int top=shown?new[]{0x525b73,0x9c3856,0xa76929}[r]:0x414f91;
 int bot=shown?new[]{0x242937,0x381529,0x3d241c}[r]:0x212960;
 if(i==hover||nearby||i==inspect)Box(g,x-3,y-3,82,66,14,0x5d83bc,0x5b80c7,i==inspect?Mint:Ink);
 Box(g,x,y,76,60,11,top,bot,shown?palette[edge]:0x626fad);
 using(var p=Round(x+3,y+3,70,54,9))using(var pen=new Pen(C(shown?palette[edge]:0x7284bf),shown?2:1)){pen.DashPattern=new float[]{4,3};g.DrawPath(pen,p);}
 if(shown){IconArt(g,items[i],x+36,y+29,1.04f);
 Box(g,x+55,y+39,16,16,4,0xffffff,0xe3eaf9,0xffffff);T(g,""+qty[i],x+63,y+47,12,0x182237,true,true);}
 else{int id=new[]{-1,-2,-1,-3,-1,-4,-3,-1,-4,-1,-2,-1}[i%12];
 IconArt(g,id,x+38,y+(hints?20:30),hints?.6f:1f);
 if(hints){T(g,result.Chance(i),x+38,y+45,13,i==result.best?Mint:Ink,true,true);if(i==result.best)using(var p=Round(x,y,76,60,11))using(var pen=new Pen(C(Mint),3))g.DrawPath(pen,p);}}
 }
 void Lesson(Graphics g){
 bool done=result.found==4;
 int last=inspect;if(last<0||(!done&&a[last]==0))last=Array.FindLastIndex(a,v=>v!=0);
 T(g,done?"Карта пройдена":last<0?"Как играть":"Разбор карточки",620,171,23,Ink,false,true);
 if(last<0){
 T(g,"Найди четыре особые награды.",620,215,16,Ink,false,true);
 T(g,"Выбери любую закрытую клетку.",620,245,15,Muted);
 string[] types={"Обычная","Редкая","Особая"};
 for(int n=0;n<3;n++){int y=297+61*n;Box(g,620,y-24,49,49,12,new[]{0x535f77,0x91273f,0x986229}[n],0x272b41,palette[n]);IconArt(g,new[]{0,4,5}[n],645,y,.87f);T(g,types[n],686,y,16,palette[n],false,true);}
 T(g,"Фон показывает саму награду.",620,480,15,Ink,false,true);
 T(g,"Рамка показывает лучшую награду",620,507,15,Muted);
 T(g,"среди соседей по четырём сторонам.",620,530,15,Muted);
 }else{
 Card(g,last,620,207);T(g,Engine.Pos(last)+"   "+namesLoot[items[last]],712,223,16,Ink,false,true);T(g,new[]{"Обычная","Редкая","Особая"}[rank[last]],712,249,15,palette[rank[last]],false,true);
 if(done){
 T(g,"Потрачено угольков",620,314,15,Muted);T(g,""+a.Count(v=>v!=0),617,359,48,Mint,false,true);
 T(g,"За сеанс пройдено карт   "+finished,620,427,16,Ink);
 T(g,"Лучший результат   "+record,620,460,16,Ink);
 T(g,"Все призы открыты. Нажми на любой,",620,507,14,Muted);T(g,"чтобы посмотреть его соседей.",620,529,14,Muted);
 }else{
 T(g,new[]{"Серая рамка","Красная рамка","Золотая рамка"}[rim[last]],620,311,19,palette[rim[last]],false,true);
 T(g,new[]{"У всех соседей обычные награды.","Рядом есть редкая награда.","Рядом есть особая награда."}[rim[last]],620,346,15,Ink);
 T(g,rim[last]==2?((Engine.Near[last]&result.known)!=0?"Рядом уже открыт особый приз.":"Ищи среди закрытых соседей."):"Особых среди этих соседей нет.",620,371,15,Muted);
 T(g,"Соседи без диагоналей",620,421,14,Muted,false,true);
 int n=0;foreach(int j in Enumerable.Range(0,30).Where(z=>(Engine.Near[last]&(1<<z))!=0)){
 int x=619+78*n++;Glass(g,x,445,68,44,12,42);T(g,Engine.Pos(j),x+34,467,16,a[j]!=0?palette[rank[j]]:Ink,true,true);}
 T(g,hints?"Подсказка включена":"Самостоятельная игра",620,532,15,Ink);
 }}
 if(done)Btn(g,"repeat","Разобрать ходы",619,577,315,49,()=>{log=true;page=Current.step/8;},2);
 else Btn(g,"retry","Повторить карту",619,577,315,49,()=>{int mask=game.mask;game=new Run();game.mask=mask;inspect=-1;hints=false;counted=true;Change();},2);
 }
 bool immediate=true; void Change(){plan=false;result=new Engine(a,true,immediate);UpdateModel();focus=-1;hover=-1;over="";page=Current.step/8;status="";Invalidate();
 if(!training)try{File.WriteAllText(save,string.Concat(a.Select(n=>n.ToString("X"))));}catch{status="Не удалось сохранить поле";}}
 void Set(int[] v){example=false;Current.Add(v,"Снимок");Change();CaptureBoard();}
 void GoToStep(int i){if(i<0||i>=Current.boards.Count)return;Current.step=i;inspect=-1;Change();}
 void NewGame(){Deal();counted=false;} void Switch(){training=!training;log=false;Change();}
 void Mark(int j,int v){int[] b=(int[])a.Clone();b[j]=v;Current.Add(b,Engine.Pos(j)+"    "+labels[v]);Change();}
 void Play(int i){plan=false;
 if(training){TrainingMove(i);return;} if(small){var menu=new ContextMenuStrip();menu.Closed+=(s,e)=>BeginInvoke(new Action(menu.Dispose));for(int z=0;z<5;z++){int c=z;menu.Items.Add(Engine.Pos(i)+"    "+labels[c],null,(s,e)=>Mark(i,c));}menu.Show(this,new Point(62+84*(i%6),216+68*(i/6)));return;}focus=i;log=false;Invalidate();}
 void ResetBoard(){if(training){NewGame();log=false;Change();}else{example=false;live.Add(new int[30],"Сброс поля");Change();}}
 void SetShape(){} 
void ResizeMode(){plan=false;log=false;small=!small;ClientSize=small?new Size(598,670):new Size(980,670);SetShape();var area=Screen.FromControl(this).WorkingArea;Left=Math.Max(area.Left,Math.Min(Left,area.Right-Width));focus=-1;Invalidate();}
 void Grid(Graphics g){
 Glass(g,21,136,555,456,25,30);
 T(g,"Открыто",41,163,14,Muted);T(g,a.Count(n=>n>0)+" / 30",112,163,15,Ink,false,true);
 if(!training)Btn(g,"strategy",immediate?"Макс. шанс  ⇄":"До финиша  ⇄",187,147,149,32,()=>{immediate=!immediate;Change();});
 T(g,"Призы",350,163,14,Muted);
 for(int i=0;i<4;i++){int x=417+37*i;if(i<result.found)Prize(g,x,163,true,.82f);else using(var p=new Pen(C(0x727282),1.6f))g.DrawPolygon(p,new[]{new Point(x,154),new Point(x-8,163),new Point(x,172),new Point(x+8,163)});}
 int k=training&&!hints?-1:result.best;
 int peak=Enumerable.Range(0,30).Where(t=>a[t]==0).Select(t=>result.counts[t]).DefaultIfEmpty(0).Max();
 int equal=Enumerable.Range(0,30).Count(t=>a[t]==0&&result.counts[t]==peak);
 bool ties=peak>0&&equal>1&&equal<=6;

 for(int col=0;col<6;col++)T(g,""+(char)(65+col),100+84*col,199,14,k>=0&&col==k%6?Mint:Muted,true,true);
 for(int row=0;row<5;row++)T(g,""+(row+1),42,246+68*row,14,k>=0&&row==k/6?Mint:Muted,true,true);
 for(int i=0;i<30;i++){
 int j=i,x=62+i%6*84,y=216+i/6*68,v=a[i];bool pick=k==i,near=hover>=0&&(Engine.Near[hover]&(1<<i))!=0;
 double q=result.total==0?0:(double)result.counts[i]/result.total;bool dim=q==0||v!=0;
 if(training){Card(g,i,x,y);Hit("cell"+i,new Rectangle(x,y,77,61),()=>Play(j));continue;} bool rare=v>=9,redLine=v>0&&((v-1)&4)!=0;v=Engine.Base(v);bool match=ties&&!pick&&v==0&&result.counts[i]==peak;
 int top=pick?0xd4ceff:match?0x393552:v>=3?0x423629:rare?0x512734:dim?0x15151b:0x2b2b35;
 int bottom=pick?0xafa3ff:match?0x2b283d:v>=3?0x2e271e:rare?0x3c1f2c:dim?0x15151b:0x26262f;
 int edge=pick?Mint:match?0x9990eb:v>=3?0x614d34:dim?0x212128:0x363640;
 Box(g,x,y,76,60,11,top,bottom,edge);
 if(v!=0)using(var p=new Pen(C(v%2==0?Gold:redLine?0xff536c:0xa7b7cd),1.8f))using(var path=Round(x+2,y+2,72,56,10)){p.DashPattern=new float[]{4,2};g.DrawPath(p,path);}
 if(v>0){if(rare)Prize(g,x+38,y+30,false,1.14f);else Prize(g,x+38,y+30,v>=3,1.14f);}
 else if(dim&&clean&&result.total>0&&hover!=i){using(var b=new SolidBrush(C(0x50505f)))g.FillEllipse(b,x+36,y+28,4,4);}
 else T(g,result.Chance(i),x+38,y+30,pick?18:16,pick?0x211c39:match?0xdcd6ff:dim?0x828298:Ink,true,true);
 if(near||i==hover||i==focus){
 using(var border=new Pen(C(i==hover||i==focus?Ink:a[hover]>0&&a[hover]%2==0?Gold:0x918ecc),1.6f))
 using(var round=Round(x-1,y-1,78,62,12))g.DrawPath(border,round);}
 Hit("cell"+i,new Rectangle(x,y,77,61),()=>Play(j));
 }
 if(training){for(int c=0;c<3;c++){int xx=50+c*139;Orb(g,xx,562,12,12,palette[c],palette[c]);T(g,new[]{"Обычная","Редкая","Особая"}[c],xx+20,568,13,Ink);}T(g,"Ходов  "+a.Count(n=>n>0),486,568,14,Ink,true,true);}else if(hover>=0)Explain(g,hover);else if(!small&&ties&&k>=0){int src=-1;for(int h=0;h<30;h++)if(a[h]!=0&&a[h]%2==0&&(Engine.Near[h]&result.known)==0&&(Engine.Near[h]&(1<<k))!=0){src=h;break;} T(g,src>=0?"Золотая рамка "+Engine.Pos(src)+"   ·   рядом есть особая награда":"Выбери клетку, чтобы отметить результат",42,568,14,Muted);}else if(ties){T(g,"Лучший шанс   "+Enumerable.Range(0,30).Where(t=>a[t]==0&&result.counts[t]==peak).Select(Engine.Pos).Aggregate((l,b)=>l+"   "+b),42,568,14,Mint,false,true);T(g,result.total.ToString("N0")+" раскл.",497,568,13,Violet,true,true);}else{Prize(g,51,568,true,.65f);T(g,"Особая",67,568,13,Muted);Prize(g,154,568,false,.71f);T(g,"Открыта",168,568,13,Muted);
 using(var p=new Pen(C(Gold),1.7f))using(var path=Round(263,561,15,14,4)){p.DashPattern=new float[]{3,2};g.DrawPath(p,path);}
 T(g,"Рядом особая",288,568,13,Muted);T(g,result.total.ToString("N0")+" раскл.",497,568,13,Violet,true,true);}
 Btn(g,"back","←",22,606,48,42,()=>GoToStep(Current.step-1),0,Current.step>0);
 Btn(g,"redo","→",77,606,48,42,()=>GoToStep(Current.step+1),0,Current.step+1<Current.boards.Count);
 if(training&&result.found==4)Btn(g,"play","Новая карта",134,606,198,42,ResetBoard,1);else if(training&&result.found<4&&!hints)Btn(g,"hint","Подсказка",134,606,198,42,()=>hints=true,1);else Btn(g,"play",k<0?"Новая карта":(training?"Открыть  ":"Отметить  ")+Engine.Pos(k),134,606,198,42,()=>{if(k>=0)Play(k);else ResetBoard();},1);
 if(training)Btn(g,"again",hints?"Скрыть шансы":"Правила",341,606,235,42,()=>{if(hints)hints=false;else Help();},2);
 else { Btn(g,"paste","Вставить    Ctrl+V",341,606,164,42,Import,2);Btn(g,"file","Файл",514,606,62,42,OpenFile); }
 }

 void Side(Graphics g){
 Glass(g,596,136,360,512,25,32);
 if(log){
 T(g,"История карты",617,169,22,Ink,false,true);
 T(g,"Выбери шаг для возврата к полю",618,204,14,Muted);
 for(int n=0;n<8;n++){int j=n+page*8;if(j>=Current.boards.Count)break;
 Btn(g,"step"+j,j.ToString("00")+"     "+Current.names[j],616,231+44*n,320,37,()=>GoToStep(j),Current.step==j?1:0);}
 Btn(g,"prev","←",617,595,52,36,()=>page--,0,page>0);Btn(g,"next","→",882,595,52,36,()=>page++,0,(page+1)*8<Current.boards.Count);T(g,(page+1)+"  /  "+((Current.boards.Count+7)/8),776,613,15,Muted,true,true);return;}
 if(training){Lesson(g);return;} if(focus>=0){
 T(g,"Ячейка  "+Engine.Pos(focus),619,170,23,Ink,false,true);
 T(g,"Укажи награду и цвет пунктира",620,204,14,Muted);
 for(int j=1;j<=4;j++){int n=j;
 Btn(g,"type"+n,n+"     "+(n>=3?"Особая":"Другая")+"   ·   "+(n%2==0?"золотая рамка":"без золотой рамки"),615,232+(n-1)*65,321,54,()=>Mark(focus,n),Engine.Base(a[focus])==n?1:n>=3?3:0);}
 Btn(g,"clear","0   Убрать отметку",615,501,321,47,()=>Mark(focus,0),0,a[focus]!=0);
 Btn(g,"cancel","Отмена   ·   Esc",615,575,321,46,()=>focus=-1);return;}
 int k=training&&!hints?-1:result.best;
 if(k<0){
 T(g,result.total==0?"Проверь поле":"Карта пройдена!",776,209,24,result.total==0?Gold:Mint,true,true);
 if(result.total==0){
 T(g,"Противоречие в отметках",776,254,15,Ink,true);
 var fixes=new List<string>();for(int i=0;i<30;i++)if(a[i]!=0){var test=(int[])a.Clone();test[i]=0;if(new Engine(test,false).total>0)fixes.Add(Engine.Pos(i));}
 T(g,fixes.Count==0?"Проверь последние ходы":"Проверь "+string.Join(", ",fixes.Take(6)),776,310,16,Gold,true,true);}
 else{Prize(g,776,312,true,3.8f);T(g,"Все четыре награды найдены",776,402,17,Ink,true,true);T(g,"Потрачено угольков   ·   "+a.Count(v=>v!=0),776,443,15,Muted,true);}
 if(result.total>0&&!example){
 bool seen=book.rows.Any(r=>r.mask==result.known);
 T(g,seen?"Уже есть в личной базе":"Можно записать в личную базу",776,474,14,Muted,true);
 Btn(g,"archive",seen?"Записать отдельный повтор":"Записать карту",618,498,316,43,()=>{
 if(!seen||MessageBox.Show(this,"Это новая партия с теми же четырьмя призами?","Повтор",MessageBoxButtons.YesNo)==DialogResult.Yes){if(book.Add(result.known)){browse=0;lab=true;community=false;}else MessageBox.Show(this,book.note);}
 },2);}
 Btn(g,"finish",result.total==0?"К истории":"Начать заново",618,565,316,52,()=>{if(result.total==0)log=true;else ResetBoard();},1);return;}
 Advice(g,k);
 }
 protected override void OnPaint(PaintEventArgs ev){
 var g=ev.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;spots.Clear();keys.Clear();actions.Clear();
 Header(g);if(lab)Analysis(g);else{Grid(g);if(!small)Side(g);}if(settings)Options(g);if(status.StartsWith("Не удалось сохранить"))T(g,status,210,658,12,Gold,true);
 }
 string FindSpot(Point p){for(int i=spots.Count-1;i>=0;i--)if(spots[i].Contains(p))return keys[i];return "";}
 public Frost(){
 SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint,true);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Frost Aurora 2.0.2 • Paste";FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterScreen;
 ClientSize=new Size(980,670);BackColor=C(Dark);KeyPreview=true;Scene();SetShape();NewGame();
 try{var s=File.ReadAllText(save).Select(z=>"0123456789ABCDEF".IndexOf(z)).ToArray();if(s.Length==30&&s.All(v=>v>=0&&v<=15)){live.boards[0]=s;if(s.Any(v=>v>0))live.names[0]="Сохранённое поле";}}catch{}
 Change();
 clock.Interval=60;clock.Tick+=(s,e)=>{if(flakes&&Visible&&Enabled&&WindowState!=FormWindowState.Minimized&&ContainsFocus){tick=(tick+1)%12500;Invalidate(new Rectangle(286,0,430,132));}};clock.Start();
 FormClosed+=(s,e)=>{clock.Dispose();art.Dispose();};
 MouseLeave+=(s,e)=>{over="";hover=-1;Invalidate();};MouseMove+=(s,e)=>{if(moving){Location=new Point(Cursor.Position.X-drag.X,Cursor.Position.Y-drag.Y);return;}
 string id=FindSpot(e.Location);if(id!=over){over=id;Cursor=id==""?Cursors.Default:Cursors.Hand;hover=id.StartsWith("cell")?int.Parse(id.Substring(4)):-1;Invalidate();}};
 MouseDown+=(s,e)=>{string id=FindSpot(e.Location);
 if(!settings&&e.Button==MouseButtons.Right&&id.StartsWith("cell")&&!training){Mark(int.Parse(id.Substring(4)),0);return;}
 if(e.Button!=MouseButtons.Left)return;
 if(id==""&&e.Y<65){moving=true;drag=e.Location;Capture=true;return;}
 Action fn;if(actions.TryGetValue(id,out fn)){fn();Invalidate();Update();}};
 MouseUp+=(s,e)=>{moving=false;Capture=false;};
 KeyDown+=(s,e)=>{
 if(settings){if(e.KeyCode==Keys.Escape){settings=false;Invalidate();}return;}if(plan&&e.KeyCode==Keys.Escape){plan=false;Invalidate();return;}if(lab){if(e.KeyCode==Keys.Escape){lab=false;Change();}return;} if(e.KeyCode==Keys.Escape){focus=-1;log=false;}
 else if(e.Control&&e.KeyCode==Keys.Z)GoToStep(Current.step-1);
 else if(e.Control&&e.KeyCode==Keys.Y)GoToStep(Current.step+1);
 else if(e.KeyCode==Keys.F2){if(small)ResizeMode();log=false;focus=-1;}
 else if(e.KeyCode==Keys.F3)ResizeMode();
 else if(focus>=0&&e.KeyValue>=48&&e.KeyValue<=52)Mark(focus,e.KeyValue-48);
 else if(e.KeyCode==Keys.Space&&(!training||hints)&&result.best>=0&&focus<0)Play(result.best);
 else if(e.Control&&e.KeyCode==Keys.V&&!training)Import();
 Invalidate();};
 AllowDrop=true;DragEnter+=(s,e)=>{if(!lab&&!training&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};DragDrop+=(s,e)=>{if(!lab&&!training)FromFile(((string[])e.Data.GetData(DataFormats.FileDrop))[0]);};
 }
 void Help(){MessageBox.Show(this,"«Фокус» заменяет 0% точками. Наведи мышь на ячейку, чтобы увидеть соседей и пояснение внизу. Сиреневый контур отмечает равные максимумы, когда их от двух до шести.\n\nКнопка над полем меняет стратегию. В плане нажми на выпавший результат для записи хода. «Макс. шанс» выбирает самый высокий процент среди закрытых клеток. «До финиша» может выбрать меньший шанс ради информации о соседях. После каждого хода обнови поле.\n\nНажми на клетку и выбери награду и рамку. Красный и серый считаются незолотыми. Правый клик снимает отметку.\n\nПробел — рекомендуемая клетка. Цифры 1–4 — выбор результата. Ctrl+Z и Ctrl+Y — назад и вперёд. F3 — компактный режим.\n\nВ тренировке выбери любую карточку. Проценты спрятаны, пока не нажмёшь «Подсказка». Фон показывает награду, рамка — лучшего соседа по вертикали или горизонтали. Нажми открытую карточку для разбора. Она не меняет основное поле. Возврат в истории и новый ход заменяют следующие шаги.\n\nВставь снимок через Ctrl+V или открой файл. Проверь распознавание.\n\nРасчёт предполагает равновероятное размещение четырёх особых наград.","Frost Aurora   /   Paste");}

 void Support(){
 using(var f=new Form{Text="Поддержать разработчика",ClientSize=new Size(398,293),BackColor=BackColor,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ShowInTaskbar=false,ShowIcon=false,MaximizeBox=false,MinimizeBox=false,KeyPreview=true}){
 f.Paint+=(s,e)=>{
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
 Prize(g,44,35,true,1);Prize(g,354,35,true,1);
 T(g,"С наступающим!",199,34,23,0x71efdb,true,true);
 T(g,"Все, кто хочет поддержать разработчика",199,76,15,0xe6f1ff,true);
 T(g,"и поздравить его с Новым годом, могут",199,98,15,0xe6f1ff,true);
 T(g,"отправить подарки через курьера в игре.",199,120,15,0xe6f1ff,true);
 Box(g,23,146,351,52,10,0x203952,0x162940,0x365471);
 T(g,"Ник",132,172,15,0xaac2da,true);
 T(g,"Quilod",220,170,24,0xffd17c,true,true);
 T(g,"Заранее спасибо!",199,218,15,0xdbeaf9,true,true);
 };
 var copy=new Tile{Text="Скопировать ник",kind="scanText",pick=true,Bounds=new Rectangle(22,239,210,39)};
 copy.Click+=(s,e)=>{try{Clipboard.SetText("Quilod");copy.Text="Ник скопирован";}catch{copy.Text="Повторить копирование";}};
 var close=new Tile{Text="Закрыть",Bounds=new Rectangle(240,239,136,39),DialogResult=DialogResult.Cancel};
 f.Controls.Add(copy);f.Controls.Add(close);f.CancelButton=close;f.ShowDialog(this);
 }
 }

 void Paste(){status="";try{using(Image im=Clipboard.GetImage()){if(im==null){status="Скопируй снимок или перетащи PNG/JPG в окно.";return;}using(var b=new Bitmap(im))Review(b);}}catch(Exception){status="Не удалось прочитать снимок. Попробуй PNG или JPG.";}}
 void LoadShot(string path){status="";try{using(var b=new Bitmap(path))Review(b);}catch{status="Не удалось открыть файл. Выбери PNG, JPG или BMP.";}}
 void Review(Bitmap b){
 Rectangle roi=Vision.Locate(b);
 while(true){
 if(roi.IsEmpty){roi=Choose(b);if(roi.IsEmpty)return;}
 if(!CheckShot(b,roi))return;
 roi=Choose(b);if(roi.IsEmpty)return;
 }}
 Rectangle Choose(Bitmap b){
 var area=Screen.FromControl(this).WorkingArea;double scale=Math.Min(1,Math.Min((area.Width-80.0)/b.Width,(area.Height-152.0)/b.Height));
 int w=(int)(b.Width*scale),h=(int)(b.Height*scale);
 using(var f=new Form{Text="Обведи поле от A1 до F5 мышью  •  Esc — отмена",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(Math.Max(390,w),h+55),BackColor=BackColor,MaximizeBox=false,MinimizeBox=false}){
 var pic=new PictureBox{Bounds=new Rectangle((f.ClientSize.Width-w)/2,0,w,h),Image=b,SizeMode=PictureBoxSizeMode.StretchImage,Cursor=Cursors.Cross};
 var ok=new Tile{Text="Проверить сетку",pick=true,Enabled=false,Bounds=new Rectangle(f.ClientSize.Width-193,h+6,180,42),DialogResult=DialogResult.OK};
 var cancel=new Tile{Text="Отмена",Bounds=new Rectangle(12,h+6,120,42),DialogResult=DialogResult.Cancel};
 Point start=Point.Empty;Rectangle r=Rectangle.Empty;bool pressed=false;
 pic.MouseDown+=(s,e)=>{start=e.Location;pressed=true;};
 pic.MouseMove+=(s,e)=>{if(!pressed)return;int x=Math.Max(0,Math.Min(w,e.X)),y=Math.Max(0,Math.Min(h,e.Y));
 r=Rectangle.FromLTRB(Math.Min(x,start.X),Math.Min(y,start.Y),Math.Max(x,start.X),Math.Max(y,start.Y));ok.Enabled=r.Height>=75&&Math.Abs((double)r.Width/r.Height-1.203)<.15;pic.Invalidate();};
 pic.MouseUp+=(s,e)=>pressed=false;
 pic.Paint+=(s,e)=>{if(r.IsEmpty)return;using(var pen=new Pen(ok.Enabled?C(Mint):C(Gold),2)){e.Graphics.DrawRectangle(pen,r);pen.Width=1;for(int j=1;j<6;j++)e.Graphics.DrawLine(pen,r.X+r.Width*j/6,r.Top,r.X+r.Width*j/6,r.Bottom);for(int j=1;j<5;j++)e.Graphics.DrawLine(pen,r.Left,r.Y+r.Height*j/5,r.Right,r.Y+r.Height*j/5);}};
 f.Controls.AddRange(new Control[]{pic,ok,cancel});f.CancelButton=cancel;f.AcceptButton=ok;
 if(f.ShowDialog(this)!=DialogResult.OK)return Rectangle.Empty;
 return Rectangle.Intersect(new Rectangle(Point.Empty,b.Size),new Rectangle((int)(r.X/scale),(int)(r.Y/scale),(int)(r.Width/scale),(int)(r.Height/scale)));
 }}
 bool CheckShot(Bitmap b,Rectangle roi){
 var view=new Vision(b,roi);int[] v=view.values;
 using(var f=new Form{Text="Frost Aurora    /    Проверка снимка",ClientSize=new Size(604,622),BackColor=BackColor,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false,KeyPreview=true}){
 var tiles=new Tile[30];
 var note=new Label{Bounds=new Rectangle(16,525,572,43),ForeColor=C(0xffcc75),Font=new Font("Segoe UI",13,GraphicsUnit.Pixel),TextAlign=ContentAlignment.MiddleCenter};
 var ok=new Tile{Bounds=new Rectangle(315,571,269,39),Text="Применить",pick=true};
 var cancel=new Tile{Bounds=new Rectangle(20,571,100,39),Text="Отмена",DialogResult=DialogResult.Cancel};
 var crop=new Tile{Text="Выделить поле",Bounds=new Rectangle(125,571,180,39),DialogResult=DialogResult.Retry};f.Controls.AddRange(new Control[]{note,ok,cancel,crop});f.CancelButton=cancel;
 f.Paint+=(s,e)=>{T(e.Graphics,"Сверь отметки с карточками",20,23,19,0xf1f6ff,false,true);T(e.Graphics,"Клик меняет отметку.  ★ особая    ● другая    + золотая рамка    ? проверь",20,51,14,0xb7d2ef);};
 Action update=()=>{
 var check=new Engine(v,false);int n=view.unsure.Count(z=>z);ok.Enabled=check.total>0&&n<30;
 note.Text=check.total==0?"Противоречие. Проверь пунктир на открытых ящиках.": "Открыто "+v.Count(z=>z!=0)+" из 30     •     Особых "+check.found+" из 4     •     Сомнительных отметок: "+n+"";
 if(check.total>0&&n>12)note.Text+="\nЕсли сетка смещена, нажми «Выделить поле».";
 for(int i=0;i<30;i++){tiles[i].Text=(view.unsure[i]?"? ":"")+Engine.Pos(i)+(new[]{"  —","  ●","  ● +","  ★","  ★ +"})[Engine.Base(v[i])];tiles[i].kind=view.unsure[i]?"support":"idleShot";tiles[i].Invalidate();}
 };
 for(int i=0;i<30;i++){
 int j=i;var item=new Tile{Bounds=new Rectangle(20+i%6*94,69+i/6*91,90,88),thumb=b,crop=view.boxes[i]};
 item.Click+=(s,e)=>{var menu=new ContextMenuStrip();string[] names={"Закрыта","Другая","Другая + золотая рамка","Особая","Особая + золотая рамка"};for(int z=0;z<5;z++){int c=z;menu.Items.Add(names[z],null,(ss,ee)=>{v[j]=c==0?0:c+(c<=2&&v[j]>=9?8:0)+(c%2==1&&v[j]>0&&((v[j]-1)&4)!=0?4:0);view.unsure[j]=false;update();});}menu.Closed+=(ss,ee)=>f.BeginInvoke(new Action(menu.Dispose));menu.Show(item,0,50);};
 tiles[i]=item;f.Controls.Add(item);}
 ok.Click+=(s,e)=>{if(view.unsure.Any(z=>z)&&MessageBox.Show(f,"Есть отметки со знаком вопроса. Применить после проверки?","Проверка",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;f.DialogResult=DialogResult.OK;};update();
 var choice=f.ShowDialog(this);if(choice==DialogResult.OK){Set(v);status="Снимок применён. Ctrl+Z вернёт прежнее поле.";}return choice==DialogResult.Retry;
 }}

 void Import(){Paste();Notice();}void Notice(){if(status.Length>0&&!status.StartsWith("Снимок применён"))MessageBox.Show(this,status,"Снимок");}void FromFile(string path){LoadShot(path);Notice();}void OpenFile(){using(var d=new OpenFileDialog{Filter="PNG, JPEG, BMP|*.png;*.jpg;*.jpeg;*.bmp"})if(d.ShowDialog(this)==DialogResult.OK)FromFile(d.FileName);}  [STAThread]static void Main(){SetProcessDPIAware();Application.EnableVisualStyles();Application.Run(new Frost());}
}










