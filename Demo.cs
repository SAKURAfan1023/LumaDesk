#if PREVIEW
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Globalization;
using System.IO;

partial class Desk {
    internal static FrameworkElement SampleSettings(){
        settings=new Window();
        foreach(var id in Titles.Keys)widgets[id]=null;
        SettingsBody();
        var content=(FrameworkElement)settings.Content;
        settings.Content=null;
        return content;
    }
}
sealed partial class BatteryCard {
    public static void Samples(){
        devices=new[]{new BluetoothPower.Device{Id="1",Name="键盘",Level=87,Link="USB"},
          new BluetoothPower.Device{Id="2",Name="鼠标",Level=46,Link="USB"},
          new BluetoothPower.Device{Id="3",Name="耳机",Level=65,Link="蓝牙"}};
        ready=true;
    }
}
// Offline WPF render. No desktop enumeration, device poll or shell calls.
static class Demo {
    static void Draw(DrawingContext d,string path,Brush b){
        d.DrawGeometry(b,null,Geometry.Parse(path));
    }
    static DrawingImage Art(int i,bool cover){
        string[] colors={"#486EFF","#EC7B52","#0F9D9B","#9D59EE","#1EAF76","#F59C2E","#E45687","#4173C3","#514399","#1187C6","#478591","#334166"};
        string[] glyphs={"\uE774","\uE715","\uE8B7","\uE8B9","\uE73E","\uE70F","\uE8D6","\uE787","\uE8A5","\uE721","\uE714","\uE713"};
        var g=new DrawingGroup();
        using(var d=g.Open()){
            if(!cover){
                d.DrawRoundedRectangle(U.Grad(colors[i],"#FF192D54",70),null,new Rect(0,0,96,96),22,22);
                d.DrawRoundedRectangle(U.Grad("#12FFFFFF",colors[i],92),null,new Rect(0,0,96,96),22,22);
                var symbol=new FormattedText(glyphs[i],CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe Fluent Icons"),52,Brushes.White,1.0);
                d.DrawText(symbol,new Point(48-symbol.Width/2,48-symbol.Height/2));
            }else{
                string[] sky={"#124979","#441B5A","#153B55"}, fog={"#7FD4EB","#FFAE83","#ADEFD8"}, titles={"TIDAL","EMBER","POLAR"};
                d.PushClip(new RectangleGeometry(new Rect(0,0,200,300)));
                d.DrawRectangle(U.Grad(sky[i],fog[i],86),null,new Rect(0,0,200,300));
                var rand=new Random(i+3);
                for(int j=0;j<58;j++)d.DrawEllipse(U.B("#99FFFFFF"),null,new Point(rand.Next(200),rand.Next(140)),.8,.8);
                d.DrawEllipse(U.B(i==1?"#FFFFC1":"#EAFFFFFF"),null,new Point(62+i*39,111-i*12),38+i*4,38+i*4);
                for(int j=0;j<5;j++){
                    var path=new StreamGeometry();
                    using(var pen=path.Open()){
                        pen.BeginFigure(new Point(0,300),true,true);
                        for(int x=0;x<=200;x+=2)pen.LineTo(new Point(x,142+25*j+31*Math.Sin(.029*x+2*i-j)+Math.Sin(x*.08+i)*6+rand.Next(4)),true,false);
                        pen.LineTo(new Point(200,300),true,false);
                    }
                    d.DrawGeometry(U.Grad(j==4?"#08152D":sky[i],j>2?"#09112D":fog[i],95),null,path);
                }
                var title=new FormattedText(titles[i],CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Georgia"),37,Brushes.White,1.0);
                d.DrawText(title,new Point(100-title.Width/2,223));d.Pop();
            }
        }
        var image=new DrawingImage(g);image.Freeze();return image;
    }
    static void Save(Canvas c,string file){
        c.Measure(new Size(c.Width,c.Height));c.Arrange(new Rect(0,0,c.Width,c.Height));c.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)(c.Width*1.5),(int)(c.Height*1.5),144,144,PixelFormats.Pbgra32);
        bmp.Render(c);var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var f=File.Create(file))encoder.Save(f);
    }
    static Canvas Scene(double w,double h){
        var c=new Canvas{Width=w,Height=h,ClipToBounds=true};
        var g=new LinearGradientBrush{StartPoint=new Point(.38,0),EndPoint=new Point(.52,1)};
        g.GradientStops.Add(new GradientStop(U.Col("#80B8ED"),0));
        g.GradientStops.Add(new GradientStop(U.Col("#C7E5FF"),.44));
        g.GradientStops.Add(new GradientStop(U.Col("#FFE5C8"),.69));
        g.GradientStops.Add(new GradientStop(U.Col("#898FD2"),1));c.Background=g;
        var scenery=new DrawingGroup();
        using(var d=scenery.Open()){
            d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,1560,880));
            d.DrawEllipse(U.B("#B2FFF8EC"),null,new Point(757,533),74,74);
            Draw(d,"M0 470 Q250 398 613 579 Q774 653 1020 489 T1560 295 L1560 880 H0 Z",U.Grad("#7777AFE9","#BEC5DDFF",72));
            Draw(d,"M0 562 Q200 520 602 633 C1014 769 1078 449 1560 434 V880 H0 Z",U.Grad("#899299DC","#CC916CBC",66));
            Draw(d,"M0 551 C501 602 570 781 974 680 Q1330 528 1560 642 V880 H0 Z",U.Grad("#A9C7F9","#405FAF",73));
            Draw(d,"M0 607 Q360 704 702 752 C1042 817 1280 576 1560 682 V880 H0 Z",U.Grad("#6486CE","#533F99",51));
            Draw(d,"M0 871 Q540 715 998 810 T1560 778 V880 H0 Z",U.Grad("#8686D6","#5CB3DA",15));
        }
        U.Add(c,new Image{Source=new DrawingImage(scenery),Stretch=Stretch.Fill},0,0,w,h);
        return c;
    }
    static void Card(Canvas scene,string key,int x,int y){
        var p=new Pane(key);Widgets.Paint(p);
        if(p.Tick!=null)p.Tick(new DateTime(2026,6,21,9,41,0));
        p.Content=null;
        var parent=(Panel)p.C.Parent;parent.Children.Remove(p.C);
        var card=Crystal.PaneFace(p);
        var b=U.Box(30,"#85F1F7FF",card);U.Shadow(b,28,8,.18);
        U.Add(scene,b,x,y,p.W,p.H);
    }
    [STAThread] static void Main(){
        var app=new Application();Data.QA=true;Data.S.Depth=0;Data.S.Style=1;
        Stats.Cpu=24;Stats.Gpu=38;Stats.Ram=52;BatteryCard.Samples();
        string[] names={"浏览器","邮件","文件","相册","待办","笔记","音乐","日历","阅读","搜索","相机","设置"};
        for(int i=0;i<names.Length;i++){
            var a=new Item("sample"+i,names[i]){Img=Art(i,false)};Catalog.All.Add(a);Data.S.Pins.Add(a.Key);
        }
        for(int i=0;i<3;i++){
            var a=new Item("cover"+i,"Sample "+i){Cover=Art(i,true)};Catalog.All.Add(a);Data.S.Games.Add(a.Key);
        }
        var c=Scene(1560,880);
        Card(c,"clock",58,133);Card(c,"system",58,339);Card(c,"places",58,627);
        Card(c,"apps",1062,72);Card(c,"games",1062,526);
        var logo=U.Text("LumaDesk",70,"#142756",true);logo.TextAlignment=TextAlignment.Center;
        U.Add(c,logo,427,270,620,100);
        var line=U.Text("微 光 桌 面    /    Windows 11",21,"#374F7D",true);line.TextAlignment=TextAlignment.Center;
        U.Add(c,line,427,372,620,40);
        Save(c,"overview.png");
        var s=Scene(690,720);var panel=Desk.SampleSettings();U.Shadow(panel,32,10,.22);
        U.Add(s,panel,100,65,490,589);Save(s,"settings.png");
    }
}
#endif

