using System;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

// Keep WPF and DWM on independent top-level surfaces. The shell is their
// owner, never their parent. Only modify the two windows created by LumaDesk.
sealed class DesktopMount {
    const int Owner=4, Previous=3, OwnerIndex=-8;
    const uint Keep=0x213;
    [DllImport("user32.dll",EntryPoint="SetWindowLongW",SetLastError=true)]
    static extern IntPtr SetOwner(IntPtr h,int index,IntPtr value);
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int code);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    static readonly ConditionalWeakTable<Pane,DesktopMount> mounts=new ConditionalWeakTable<Pane,DesktopMount>();
    static IntPtr shell;
    IntPtr front,glass,oldFront,oldGlass;
    public static bool Changing{get;private set;}
    public static bool Supported(IntPtr root){
        return !Data.QA&&root!=IntPtr.Zero&&root==Native.GetShellWindow();
    }
    public static bool Inside(IntPtr h){
        return shell!=IntPtr.Zero&&GetWindow(h,Owner)==shell;
    }
    static void Change(IntPtr h,IntPtr target){
        if(h!=IntPtr.Zero&&IsWindow(h))SetOwner(h,OwnerIndex,IsWindow(target)?target:IntPtr.Zero);
    }
    void Restore(){
        Change(front,oldFront);Change(glass,oldGlass);
    }
    void Lower(){
        var before=GetWindow(shell,Previous);
        while(before!=IntPtr.Zero&&(before==front||before==glass))before=GetWindow(before,Previous);
        if(before!=IntPtr.Zero&&(Native.GetWindowLong(before,-20)&8)!=0)before=IntPtr.Zero;
        Native.SetWindowPos(front,before,0,0,0,0,Keep);
        if(glass!=IntPtr.Zero)Native.SetWindowPos(glass,front,0,0,0,0,Keep);
    }
    public static bool Attach(Pane w,IntPtr root,bool lower=false){
        if(Changing||w.Moving||!Supported(root))return false;
        var h=new WindowInteropHelper(w).Handle;var g=Backdrop.AnyHandle(w);
        if(h==IntPtr.Zero)return false;
        shell=root;
        DesktopMount m;
        bool known=mounts.TryGetValue(w,out m);
        bool intact=known&&m.front==h&&m.glass==g&&Inside(h)&&(g==IntPtr.Zero||Inside(g));
        if(intact&&!lower)return true;
        Changing=true;
        try{
            if(!intact){
                if(known){m.Restore();mounts.Remove(w);}
                m=new DesktopMount{front=h,glass=g,oldFront=GetWindow(h,Owner),
                    oldGlass=g==IntPtr.Zero?IntPtr.Zero:GetWindow(g,Owner)};
                Change(g,root);Change(h,root);
                if(!Inside(h)||(g!=IntPtr.Zero&&!Inside(g))){m.Restore();return false;}
                mounts.Add(w,m);
            }
            m.Lower();
            return true;
        }finally{Changing=false;Backdrop.EnsureAligned(w);}
    }
    public static void Float(Pane w){
        DesktopMount m;
        if(Changing||!mounts.TryGetValue(w,out m))return;
        Changing=true;
        try{m.Restore();mounts.Remove(w);}
        finally{Changing=false;Backdrop.EnsureAligned(w);}
    }
}

