using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using P=System.IntPtr;
class DesktopFrame:IDisposable{
 [DllImport("d3d11.dll")] static extern int D3D11CreateDevice(P adapter,int type,P sw,uint flags,P levels,uint n,uint ver,out P device,out uint level,out P ctx);
 [DllImport("user32.dll")] static extern P GetForegroundWindow();
 delegate int Parent(P a,out P b);
 delegate int Output(P a,uint i,out P b);
 delegate int Duplicate(P a,P d,out P b);
 delegate int Acquire(P a,uint ms,P inf,out P r);
 delegate int End(P a);
 delegate void Desc(P a,[Out] uint[] desc);
 delegate int Create(P a,uint[] desc,P src,out P dst);
 delegate void Copy(P c,P dst,uint di,uint x,uint y,uint z,P src,uint si,uint[] rect);
 [StructLayout(LayoutKind.Sequential)]struct Data{public P ptr;public uint pitch,depth;}
 delegate int Map(P c,P tex,uint sub,uint type,uint flags,out Data data);
 delegate void Unmap(P c,P tex,uint sub);
 static T Fn<T>(P p,int index) where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(p),index*P.Size),typeof(T)) as T;}
 static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
 static P Query(P p,string id){P v;Guid g=new Guid(id);Check(Marshal.QueryInterface(p,ref g,out v));return v;}
 static void Drop(ref P p){if(p!=P.Zero){Marshal.Release(p);p=P.Zero;}}
 P dev,ctx,dup,staging;
 Size size;
 void Init(){
  uint lev;Check(D3D11CreateDevice(P.Zero,1,P.Zero,32,P.Zero,0,7,out dev,out lev,out ctx));
  P dx=P.Zero,ad=P.Zero,o=P.Zero,o1=P.Zero;
  try{
   dx=Query(dev,"54ec77fa-1377-44e6-8c32-88fd5f44c84c");Check(Fn<Parent>(dx,7)(dx,out ad));
   Check(Fn<Output>(ad,7)(ad,0,out o));o1=Query(o,"00cddea8-939b-4b83-a340-a685226666cc");
   Check(Fn<Duplicate>(o1,22)(o1,dev,out dup));
  }finally{Drop(ref o1);Drop(ref o);Drop(ref ad);Drop(ref dx);}
 }
 public Bitmap Grab(P game,Rectangle area){
  if(game==P.Zero||GetForegroundWindow()!=game)return null;
  if(dup==P.Zero)Init();
  P info=Marshal.AllocHGlobal(96),res=P.Zero,tex=P.Zero;
  bool acquired=false;
  try{
   int hr=Fn<Acquire>(dup,8)(dup,40,info,out res);
   if(hr==unchecked((int)0x887A0027))return null;
   Check(hr);acquired=true;
   tex=Query(res,"6f15aaf2-d208-4e89-9ab4-489535d34f9c");
   uint[] desc=new uint[11];Fn<Desc>(tex,10)(tex,desc);
   if(area.X<0||area.Y<0||area.Right>desc[0]||area.Bottom>desc[1]||area.IsEmpty||desc[4]!=87)return null;
   if(staging==P.Zero||size!=area.Size){
    Drop(ref staging);size=area.Size;
    uint[] d={(uint)size.Width,(uint)size.Height,1,1,87,1,0,3,0,0x20000,0};
    Check(Fn<Create>(dev,5)(dev,d,P.Zero,out staging));
   }
   uint[] box={(uint)area.Left,(uint)area.Top,0,(uint)area.Right,(uint)area.Bottom,1};
   Fn<Copy>(ctx,46)(ctx,staging,0,0,0,0,tex,0,box);
   Data m;Check(Fn<Map>(ctx,14)(ctx,staging,0,1,0,out m));
   try{
    if(GetForegroundWindow()!=game)return null;
    using(Bitmap b=new Bitmap(size.Width,size.Height,(int)m.pitch,PixelFormat.Format32bppRgb,m.ptr))return b.Clone(new Rectangle(Point.Empty,size),PixelFormat.Format32bppRgb);
   }finally{Fn<Unmap>(ctx,15)(ctx,staging,0);}
  }finally{Drop(ref tex);Drop(ref res);if(acquired)Fn<End>(dup,14)(dup);Marshal.FreeHGlobal(info);}
 }
 public void Dispose(){Drop(ref staging);Drop(ref dup);Drop(ref ctx);Drop(ref dev);}
}

