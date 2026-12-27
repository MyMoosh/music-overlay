using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
static class SpotifyLevel{
 delegate int Endpoint(IntPtr self,int flow,int role,out IntPtr device);
 delegate int Activate(IntPtr self,ref Guid iid,int context,IntPtr args,out IntPtr result);
 delegate int GetPtr(IntPtr self,out IntPtr result);
 delegate int GetInt(IntPtr self,out int n);
 delegate int Item(IntPtr self,int n,out IntPtr result);
 delegate int Read(IntPtr self,out float value);
 delegate int Write(IntPtr self,float value,ref Guid context);
 delegate int WriteMute(IntPtr self,int mute,ref Guid context);
 static T Fn<T>(IntPtr p,int n) where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(p),n*IntPtr.Size),typeof(T)) as T;}
 static void Free(IntPtr p){if(p!=IntPtr.Zero)Marshal.Release(p);}
 static IntPtr Q(IntPtr p,string id){Guid g=new Guid(id);IntPtr r;Marshal.ThrowExceptionForHR(Marshal.QueryInterface(p,ref g,out r));return r;}
 public static int Access(int level){
 IntPtr root=IntPtr.Zero,en=root,dev=root,mgr=root,list=root;
 int result=-1;
 try{
 root=Marshal.GetIUnknownForObject(Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))));
 en=Q(root,"A95664D2-9614-4F35-A746-DE8DB63617E6");
 Marshal.ThrowExceptionForHR(Fn<Endpoint>(en,4)(en,0,1,out dev));
 Guid guid=new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");
 Marshal.ThrowExceptionForHR(Fn<Activate>(dev,3)(dev,ref guid,23,IntPtr.Zero,out mgr));
 Marshal.ThrowExceptionForHR(Fn<GetPtr>(mgr,5)(mgr,out list));
 int count;Fn<GetInt>(list,3)(list,out count);
 for(int i=0;i<count;i++){
 IntPtr session=IntPtr.Zero,control=session,volume=session;
 try{
 if(Fn<Item>(list,4)(list,i,out session)<0)continue;
 control=Q(session,"bfb7ff88-7239-4fc9-8fa2-07c950be9c6d");
 int pid;if(Fn<GetInt>(control,14)(control,out pid)<0||pid<=0)continue;
 using(var p=Process.GetProcessById(pid))if(!String.Equals(p.ProcessName,"Spotify",StringComparison.OrdinalIgnoreCase))continue;
 volume=Q(session,"87ce5498-68d6-44e5-9215-6da47ef883d8");
 Guid empty=Guid.Empty;
 if(level>=0){
  Marshal.ThrowExceptionForHR(Fn<Write>(volume,3)(volume,level/100f,ref empty));
  if(level>0)try{Fn<WriteMute>(volume,5)(volume,0,ref empty);}catch{}
 }
 int muted=0;try{Fn<GetInt>(volume,6)(volume,out muted);}catch{}
 float f;if(Fn<Read>(volume,4)(volume,out f)>=0)result=muted!=0?0:(int)Math.Round(f*100);
 }catch{}finally{Free(volume);Free(control);Free(session);}
 }
 }catch{}finally{Free(list);Free(mgr);Free(dev);Free(en);Free(root);}
 return result;}
}
