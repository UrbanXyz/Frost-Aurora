using System;
using System.Linq;
using System.Collections.Generic;
class Bench{
 static int[] a=new int[30],hist=new int[31],times=new int[1<<16];
 static int key(int mask){int v=0;for(int j=0;j<30;j++)if((mask&(1<<j))!=0)v=v*31+j;return v;}
 static Dictionary<int,int> prev=new Dictionary<int,int>();
 static int better,worse;
 static void Run(bool old,int depth,int mask,int found){
  if(found==4){for(int i=0;i<30;i++)if(a[i]!=0&&((a[i]%2==0)!=((Engine.Near[i]&mask)!=0)))return;hist[depth]++;if(mask==((1<<11)|(1<<21)|(1<<23)|(1<<24))||mask==((1<<11)|(1<<21)|(1<<23)|(1<<28)))Console.WriteLine("screen "+mask+" "+depth);if(old)prev[mask]=depth;else if(prev[mask]>depth)better++;else if(prev[mask]<depth)worse++;return;}
  int k,c,e,t;int[] num;
  if(old){var p=new Old(a);t=p.total;if(t==0)return;k=p.best;c=p.counts[k];e=p.edge[k];num=p.counts;}
  else{var p=new Engine(a);t=p.total;if(t==0)return;k=p.best;if(k<0||a[k]!=0||Enumerable.Range(0,30).Any(i=>a[i]==0&&p.counts[i]>p.counts[k]))throw new Exception();c=p.counts[k];e=p.edge[k];num=p.counts;}
  if(depth==0)Console.Write("start "+Engine.Pos(k)+" ");
  for(int j=1;j<=4;j++){
   if((j<3?c==t:c==0)||(j%2==1?e==t:e==0))continue;
   a[k]=j;Run(old,depth+1,mask|(j>=3?1<<k:0),found+(j>=3?1:0));a[k]=0;
  }
 }
 static void Test(bool old,double w){
  Array.Clear(hist,0,31);better=worse=0;var timer=System.Diagnostics.Stopwatch.StartNew();
  Run(old,0,0,0);if(hist.Sum()!=27405)throw new Exception();
  Console.WriteLine("{0} avg {1:F4} better {2} worse {3} [{4}] ms {5}",old?"old":w.ToString(),hist.Select((x,i)=>x*i).Sum()/27405.0,better,worse,string.Join(" ",hist.Skip(4).Take(16)),timer.ElapsedMilliseconds);
  foreach(int i in new[]{1,4,6,8,16,19,26})a[i]=1;
  a[20]=2;a[11]=a[21]=a[23]=3;
  var q=new Engine(a,true,false);
  if(q.total!=2||q.counts[24]!=1||q.counts[28]!=1||q.worst!=2||q.expected!=1.5)throw new Exception("screen");
  foreach(int i in new[]{24,28}){a[i]=1;if(new Engine(a).best!=52-i)throw new Exception("miss");a[i]=3;if(new Engine(a).found!=4)throw new Exception("hit");a[i]=0;}
  Array.Clear(a,0,30);
 }
 static void Main(string[] args){a[0]=4;a[8]=a[22]=a[24]=1;a[10]=3;a[16]=2;
var p=new Engine(a);Console.WriteLine("before "+Engine.Pos(p.best)+" "+p.counts[p.best]+"/"+p.total);
if(p.best!=1||p.total!=23||p.counts[6]!=12)throw new Exception();
a[1]=4;p=new Engine(a);Console.WriteLine("after "+Engine.Pos(p.best)+" "+p.counts[p.best]+"/"+p.total);
if(p.total!=12||p.found!=3)throw new Exception();
Array.Clear(a,0,30);Test(true,1);Test(false,1);}
}





class Old { public static int Base(int v){return v==0?0:1+(v-1)%4;}
 public static int[] Near=Enumerable.Range(0,30).Select(i=>(i%6>0?1<<(i-1):0)|(i%6<5?1<<(i+1):0)|(i>=6?1<<(i-6):0)|(i<24?1<<(i+6):0)).ToArray();
 public static string Pos(int i){return ""+(char)(65+i%6)+(1+i/6);}
 public int[] counts=new int[30], edge=new int[30];
 int[] both=new int[30];public int total,found,best=-1,open,known,blocked;
 List<int> needs=new List<int>();
 public Old(int[] a){
  for(int i=0;i<30;i++)if(a[i]!=0){
   open|=1<<i;
   if(Base(a[i])>=3){known|=1<<i;found++;}
   if(a[i]%2==0)needs.Add(Near[i]);else blocked|=Near[i];
  }
  if((known&blocked)!=0||found>4)return;
  Walk(0,4-found,known);
  double top=-1;
  for(int i=0;i<30;i++)if(counts[i]>0&&(open&(1<<i))==0){
   int n=0;for(int j=0;j<30;j++)if((Near[i]&(1<<j))!=0&&counts[j]>0&&counts[j]<total)n++;
   double balance=1;foreach(int num in new[]{both[i],edge[i]-both[i],counts[i]-both[i],total-counts[i]-edge[i]+both[i]})balance-=Math.Pow((double)num/total,2);
   double score=counts[i]*100+balance*10+n*.00001-(Math.Abs(i%6-2.5)+Math.Abs(i/6-1))*.000001;
   if(score>top){top=score;best=i;}
  }
 }
 void Walk(int start,int left,int mask){
  if(left>0){for(int i=start;i<=30-left;i++)if(((open|blocked)&(1<<i))==0)Walk(i+1,left-1,mask|(1<<i));return;}
  foreach(int m in needs)if((mask&m)==0)return;
  total++;
  for(int i=0;i<30;i++){if((mask&(1<<i))!=0)counts[i]++;if((mask&Near[i])!=0){edge[i]++;if((mask&(1<<i))!=0)both[i]++;}}
 }
 public string Chance(int i){int c=counts[i];return total==0?"—":c==total?"100%":c==0?"0%":Math.Min(99.9,Math.Max(.1,Math.Round(100.0*c/total,1))).ToString("0.#")+"%";}
 public static int[] Demo(){int[] a=new int[30];foreach(int i in new[]{0,4,7,12,18,19,24})a[i]=1;foreach(int i in new[]{22,25})a[i]=2;a[21]=a[26]=4;return a;}
}



