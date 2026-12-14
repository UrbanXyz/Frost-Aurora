using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;

class Engine {
 public static int[] Near=Enumerable.Range(0,30).Select(i=>(i%6>0?1<<(i-1):0)|(i%6<5?1<<(i+1):0)|(i>=6?1<<(i-6):0)|(i<24?1<<(i+6):0)).ToArray();
 public static string Pos(int i){return ""+(char)(65+i%6)+(1+i/6);}
 public int[] counts=new int[30], edge=new int[30];
 public int total,found,best=-1,open,known,blocked;
 List<int> needs=new List<int>();
 public Engine(int[] a){
  for(int i=0;i<30;i++)if(a[i]!=0){
   open|=1<<i;
   if(a[i]>=3){known|=1<<i;found++;}
   if(a[i]%2==0)needs.Add(Near[i]);else blocked|=Near[i];
  }
  if((known&blocked)!=0||found>4)return;
  Walk(0,4-found,known);
  double top=-1;
  for(int i=0;i<30;i++)if(counts[i]>0&&(open&(1<<i))==0){
   int n=0;for(int j=0;j<30;j++)if((Near[i]&(1<<j))!=0&&counts[j]>0&&counts[j]<total)n++;
   double q=(double)edge[i]/total;
   double score=counts[i]*100+q*(1-q)*10+n*.01-(Math.Abs(i%6-2.5)+Math.Abs(i/6-1))*.001;
   if(score>top){top=score;best=i;}
  }
 }
 void Walk(int start,int left,int mask){
  if(left>0){for(int i=start;i<=30-left;i++)if(((open|blocked)&(1<<i))==0)Walk(i+1,left-1,mask|(1<<i));return;}
  foreach(int m in needs)if((mask&m)==0)return;
  total++;
  for(int i=0;i<30;i++){if((mask&(1<<i))!=0)counts[i]++;if((mask&Near[i])!=0)edge[i]++;}
 }
 public string Chance(int i){int c=counts[i];return total==0?"—":c==total?"100%":c==0?"0%":Math.Min(99.9,Math.Max(.1,Math.Round(100.0*c/total,1))).ToString("0.#")+"%";}
 public static int[] Demo(){int[] a=new int[30];foreach(int i in new[]{0,4,7,12,18,19,24})a[i]=1;foreach(int i in new[]{22,25})a[i]=2;a[21]=a[26]=4;return a;}
 public static int[] Read(Bitmap b){
  int[] a=new int[30];double sx=b.Width/5.925,sy=b.Height/4.925;
  for(int i=0;i<30;i++){
   int blue=0,gold=0,orange=0,red=0,gray=0;
   for(int y=0;y<92;y+=2)for(int x=0;x<92;x+=2){
    Color c=b.GetPixel((int)((i%6+x*.01)*sx),(int)((i/6+y*.01)*sy));
    int r=c.R,g=c.G,v=c.B;
    int d=Math.Min(Math.Min(x,92-x),Math.Min(y,92-y));
    if(d<=6){if(r>150&&r>g+26&&g>v+45)orange++;if(r>155&&r>g+75&&g<v+18)red++;if(r>128&&Math.Abs(r-v)<24&&Math.Abs(g-v)<24)gray++;}
    if(d>=9&&d<=17){if(v>r+22&&v>g+15)blue++;if(r>g+22&&g>v+18)gold++;}
   }
   if(blue>240&&orange<12&&red<12)continue;
   if(orange<10&&red<10&&gray<10)return null;
   a[i]=(gold>145?3:1)+(orange>=10?1:0);
  }return a;
 }
}
class Tile:Button {
 public int value; public bool pick,off,hot,down;public string kind="";
 public Tile(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;UseVisualStyleBackColor=false;Cursor=Cursors.Hand;TabStop=true;BackColor=Frost.C(0x0b1423);}
 protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hot=down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
 protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
 bool cell=kind=="cell",gold=value>=3||kind=="support",accent=pick||kind=="scan",head=kind=="head";
 int top=accent?0x94fdeb:gold?0x624629:off?0x131f31:cell?0x243b59:0x1a2c43;
 int bottom=accent?0x36d5ca:gold?0x362b24:off?0x101c2c:cell?0x192c46:0x15253a;
 int line=accent?0xa9fff4:gold?0x976837:off?0x203147:cell?0x355170:0x2a405a;
 bool hover=Enabled&&(hot||Focused&&ShowFocusCues);
 if(!head||hover)Frost.Box(g,1,1,Width-3,Height-3,cell?10:9,top,bottom,hover?0x92eadd:line);
 if(hover||down)using(var p=Frost.Round(1,1,Width-3,Height-3,10))using(var br=new SolidBrush(Color.FromArgb(down?40:18,down?Color.Black:Color.White)))g.FillPath(br,p);
 if(value==2||value==4)using(var p=Frost.Round(2,2,Width-5,Height-5,9))using(var pen=new Pen(Frost.C(0xffbf55),2)){pen.DashPattern=new float[]{4,2};g.DrawPath(pen,p);}
 int x=Width/2,y=Height/2+(down?1:0);
 int fg=!Enabled?0x62748d:accent?0x082836:off?0x647d98:kind=="live"?0x60efdc:kind=="support"?0xffd487:0xe6f1ff;
 if(cell&&value>0){Frost.Prize(g,x,y,gold,1);return;}
 if(pick&&cell){using(var br=new SolidBrush(Frost.C(0x11615f)))g.FillEllipse(br,x-2,7,4,4);}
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
 void Landscape(Graphics g){
 var saved=g.Save();using(var clip=Round(18,55,426,112,16)){g.SetClip(clip);
 using(var sky=new LinearGradientBrush(new Rectangle(18,55,426,112),C(0x152747),C(0x508fae),90f))g.FillPath(sky,clip);
 var rnd=new Random(14);
 for(int x=180;x<450;x++){
 double k=Math.Sin(x*.034)+.42*Math.Sin(x*.062);
 int y=(int)(93+k*12);int alpha=(int)(80+40*Math.Sin(x*.03)+rnd.Next(25));
 using(var b=new LinearGradientBrush(new Rectangle(x,40,1,y-39),Color.Transparent,Color.FromArgb(alpha,68,255,194),90f))g.FillRectangle(b,x,40,1,y-40);
 using(var b=new LinearGradientBrush(new Rectangle(x,y-1,1,22),Color.FromArgb(alpha,68,255,194),Color.Transparent,90f))g.FillRectangle(b,x,y,1,20);}
 for(int i=0;i<85;i++){int x=rnd.Next(20,445),y=rnd.Next(56,135);float d=(float)rnd.NextDouble()*1.7f+.4f;g.FillEllipse(Brushes.AliceBlue,x,y,d,d);}
 for(int r=36;r>10;r--)using(var b=new SolidBrush(Color.FromArgb(5,206,251,255)))g.FillEllipse(b,362-r,88-r,r*2,r*2);
 g.FillEllipse(Brushes.LightCyan,351,77,22,22);
 foreach(int[] m in new[]{new[]{243,105,66},new[]{337,112,65},new[]{395,96,72},new[]{298,88,77},new[]{430,111,65}}){
 int x=m[0],y=m[1],w=m[2];
 using(var br=new SolidBrush(C(0x285174)))g.FillPolygon(br,new[]{new Point(x-w,160),new Point(x-17,y+14),new Point(x-11,y+12),new Point(x,y),new Point(x+w,160)});
 using(var br=new SolidBrush(C(0x193551)))g.FillPolygon(br,new[]{new Point(x-4,160),new Point(x+4,y+17),new Point(x,y),new Point(x+w,160)});
 using(var br=new SolidBrush(C(0xbde9f2)))g.FillPolygon(br,new[]{new Point(x-27,y+24),new Point(x-17,y+14),new Point(x-11,y+12),new Point(x,y),new Point(x+19,y+(160-y)*19/w),new Point(x+3,y+8),new Point(x+5,y+18),new Point(x-3,y+10),new Point(x-13,y+20),new Point(x-12,y+16)});}
 for(int layer=0;layer<2;layer++)using(var br=new SolidBrush(C(layer==0?0x17354b:0x0b2138))){
 for(int x=184;x<462;x+=rnd.Next(4,10)){int h=rnd.Next(16,39)+(int)(10*Math.Cos(x*.045))+layer*5;if(x>413)h+=25;
 for(int n=0;n<6;n++){int y=171-h+n*h/7,w=(int)(h*(.06+n*.023));g.FillPolygon(br,new[]{new Point(x,y),new Point(x-w,y+h/3),new Point(x+w,y+h/3)});}}}
 using(var shade=new LinearGradientBrush(new Rectangle(17,54,277,116),C(0x142a43),Color.FromArgb(0,20,42,67),0f)){shade.Blend=new Blend{Positions=new float[]{0,.5f,1},Factors=new float[]{0,.1f,1}};g.FillRectangle(shade,18,55,274,113);}
 g.Restore(saved);using(var p=new Pen(C(0x30516c)))g.DrawPath(p,clip);}
 }
 Tile[] cells=new Tile[30];Tile mark,undo,pin;Label status;Engine result;ToolTip tips=new ToolTip();Bitmap art;
 int[] a=new int[30];Stack<int[]> history=new Stack<int[]>();
 string save=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FrostGrid-Paste.state");
 Tile B(string text,int x,int y,int w,int h,string style,Action action,string tip=""){
 var b=new Tile{Text=text,Bounds=new Rectangle(x,y,w,h),kind=style};b.Click+=(s,e)=>action();Controls.Add(b);if(tip!="")tips.SetToolTip(b,tip);return b;}
 protected override void OnPaint(PaintEventArgs ev){
 var g=ev.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;if(result==null)return;
 g.DrawImageUnscaled(art,0,0);
 Engine e=result;int k=e.best;
 T(g,"Снежный радар",51,17,18,0xeaf5ff,false,true); T(g,"powered UmbraXyz",52,38,12,0x71efdb);
 T(g,k<0?"СОСТОЯНИЕ ПОЛЯ":"СЛЕДУЮЩИЙ ХОД",34,78,11,0x9fe5eb,false,true);
 if(k>=0){T(g,Engine.Pos(k),32,111,39,0xf2fbff,false,true);T(g,e.Chance(k),103,113,26,0x6cf8da,false,true);}
 else T(g,e.total==0?"Проверь отметки":"Все 4 найдены",32,111,21,0xffd485,false,true);
 T(g,"Открыто "+a.Count(n=>n>0)+" из 30",34,145,13,0xc0d5ed);
 T(g,"ОСОБЫЕ",18,193,11,0x9db3cb,false,true);
 for(int i=0;i<4;i++){int x=90+22*i;if(i<e.found)Prize(g,x,193,true,.62f);else using(var p=new Pen(C(0x536985),1.5f))g.DrawPolygon(p,new[]{new Point(x,186),new Point(x+6,193),new Point(x,200),new Point(x-6,193)});}
 T(g,e.found+" / 4",174,193,14,0xffcc75,false,true);
 T(g,"Раскладов   "+e.total.ToString("N0"),369,193,14,0xacc4db,true);
 for(int i=0;i<6;i++)T(g,""+(char)(65+i),69+68*i,224,13,k>=0&&i==k%6?0x63efd6:0x849fbb,true,true);
 for(int i=0;i<5;i++)T(g,""+(i+1),22,264+i*59,13,k>=0&&i==k/6?0x63efd6:0x849fbb,true,true);
 Prize(g,31,545,true,.7f);T(g,"Особая",45,545,13,0xb7cade);
 Prize(g,132,545,false,.8f);T(g,"Открыта",144,545,13,0xb7cade);
 using(var p=new Pen(C(0xffbf55),1.5f))using(var r=Round(241,538,15,14,4)){p.DashPattern=new float[]{3,2};g.DrawPath(p,r);}
 T(g,"Рядом есть особая",264,545,13,0xb7cade);
 }
 Point drag;bool moving;
 public Frost(){
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Снежный радар — Вставка снимков";ClientSize=new Size(462,692);BackColor=C(0x0b1423);FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
 art=new Bitmap(462,692);using(var g=Graphics.FromImage(art)){g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;Landscape(g);
 using(var p=new Pen(C(0x2a415b)))g.DrawRectangle(p,0,0,461,691);
 using(var p=new Pen(C(0x75f2de),2)){var st=g.Save();g.TranslateTransform(32,26);for(int i=0;i<6;i++){g.RotateTransform(60);g.DrawLine(p,0,0,0,-13);g.DrawLines(p,new[]{new Point(-4,-10),new Point(0,-6),new Point(4,-10)});}g.Restore(st);}}
 MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){drag=e.Location;moving=true;Capture=true;}};MouseUp+=(s,e)=>{moving=false;Capture=false;};MouseMove+=(s,e)=>{if(moving)Location=new Point(Cursor.Position.X-drag.X,Cursor.Position.Y-drag.Y);};
 B("Поддержать",213,9,109,35,"support",Support); B("?",326,9,38,34,"head",Help,"Как пользоваться");
 B("−",366,9,38,34,"head",()=>WindowState=FormWindowState.Minimized,"Свернуть");
 B("×",405,9,38,34,"head",Close,"Закрыть");
 for(int i=0;i<30;i++){int j=i;cells[i]=B("",38+i%6*68,237+i/6*59,63,54,"cell",()=>Edit(j));}
 mark=B("Отметить ход",18,570,202,43,"action",()=>{if(result.best>=0)Edit(result.best);});mark.pick=true; B("Вставить снимок   Ctrl+V",226,570,218,43,"paste",Paste,"Вставить поле из буфера обмена");
 undo=B("Назад",18,619,80,35,"",()=>{if(history.Count>0){a=history.Pop();RefreshBoard();}},"Отменить ход  •  Ctrl+Z");
 B("Пример",104,619,86,35,"",()=>{Set(Engine.Demo());});
 B("Сброс",196,619,78,35,"",()=>{Set(new int[30]);});
 pin=B("Поверх окон",280,619,164,35,"idle",()=>{TopMost=!TopMost;pin.kind=TopMost?"live":"idle";pin.Invalidate();});
 status=new Label{Text="Вставь снимок поля через Ctrl+V или отметь ячейку вручную.",Bounds=new Rectangle(16,655,430,35),TextAlign=ContentAlignment.MiddleCenter,ForeColor=C(0x9bb4ce),Font=new Font("Segoe UI",12,GraphicsUnit.Pixel)};Controls.Add(status);
 FormClosed+=(s,e)=>{art.Dispose();tips.Dispose();};

 KeyPreview=true;KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.V)Paste();if(e.Control&&e.KeyCode==Keys.Z)undo.PerformClick();};
 try{int[] saved=File.ReadAllText(save).Select(c=>c-'0').ToArray();if(saved.Length==30&&saved.All(n=>n>=0&&n<=4))a=saved;}catch{}
 RefreshBoard();
 }
 void Set(int[] v){status.Text="Вставь снимок поля через Ctrl+V или отметь ячейку вручную.";if(v.SequenceEqual(a))return;history.Push(a);a=v;RefreshBoard();}
 void RefreshBoard(){
 result=new Engine(a);Engine e=result;int k=e.best;undo.Enabled=history.Count>0; mark.Enabled=k>=0;mark.pick=k>=0;mark.Text=k<0?(e.total==0?"Проверь отметки":"Карта пройдена"):"Отметить ход  "+Engine.Pos(k);mark.Invalidate();
 for(int i=0;i<30;i++){Tile b=cells[i];int v=a[i];
 b.value=v;b.pick=k==i;b.off=e.counts[i]==0||v>0;
 b.Text=v>0?"":e.Chance(i);
 b.AccessibleName=Engine.Pos(i)+"   "+(v==0?b.Text:(v>=3?"Особая":"Другая")+(v%2==0?" • золотая рамка":" • без золотой рамки"));
 tips.SetToolTip(b,b.AccessibleName);b.Invalidate();}
 Invalidate();
 try{File.WriteAllText(save,string.Concat(a));}catch{}
 }
 void Edit(int i){
 using(Form f=new Form{Text="Ячейка "+Engine.Pos(i),BackColor=BackColor,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(364,295),ShowInTaskbar=false,MinimizeBox=false,MaximizeBox=false}){
 string[] names={"Убрать отметку","Другая   /   без золотой рамки","Другая   /   золотая рамка","Особая   /   без золотой рамки","Особая   /   золотая рамка"};
 for(int n=0;n<5;n++){int j=n;var item=new Tile{Text=names[n],Bounds=new Rectangle(15,14+(n==0?4:n-1)*54,334,47),pick=a[i]==n};item.Click+=(s,e)=>{var v=(int[])a.Clone();v[i]=j;Set(v);f.Close();};f.Controls.Add(item);}
 f.KeyPreview=true;f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)f.Close();};f.ShowDialog(this);}}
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

 void Help(){MessageBox.Show("Сделай снимок через Win+Shift+S от внешнего угла A1 до внешнего угла F5 без отступов и текста. Вернись в приложение и нажми Ctrl+V. Проверь распознавание. Снимки не сохраняются.\n\nНажми на любую ячейку или выбери предложенный ход. Укажи цвет фона награды и пунктирной рамки. Серый и красный считаются незолотыми. Для новой карты нажми «Сброс». Ctrl+Z отменяет последнее изменение.\n\nРасчёт предполагает равновероятное размещение четырёх особых наград. Сохраняются только отметки.","Вставка снимков");}
 bool Valid(Size z){return z.Width>=240&&z.Height>=200&&Math.Abs((double)z.Width/z.Height-1.203)<.035;}
 void Paste(){try{using(Image im=Clipboard.GetImage()){if(im!=null&&Valid(im.Size)){using(Bitmap b=new Bitmap(im))Accept(b);}else status.Text="Скопируй снимок только поля 6 × 5 без отступов.";}}catch{status.Text="Не удалось прочитать изображение.";}}
 void Accept(Bitmap b){int[] v=Engine.Read(b);if(v==null||new Engine(v).total==0){status.Text="Поле не распознано. Проверь границы снимка или введи вручную.";return;}
 Set(v);status.Text="Снимок принят. Проверь фон и рамки. Для правки нажми клетку.";}
 [STAThread]static void Main(){SetProcessDPIAware();Application.EnableVisualStyles();Application.Run(new Frost());}
}




