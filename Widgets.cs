using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Globalization;
using Path=System.Windows.Shapes.Path;
static class Widgets{
 static CultureInfo cn=CultureInfo.GetCultureInfo("zh-CN");
 public static void Paint(Pane w){
 switch(w.Id){case "apps":Launcher.Apps(w);break;case "games":Launcher.Games(w);break;case "clock":Clock(w);break;case "system":Activity.Paint(w);break;case "places":Places(w);break;}}
 static Path Shape(string d,Brush fill){return new Path{Data=Geometry.Parse(d),Fill=fill,IsHitTestVisible=false};}
 static Ellipse Ball(double size,Brush b){return new Ellipse{Width=size,Height=size,Fill=b,IsHitTestVisible=false};}
 static void Clock(Pane w){
 w.Init(356,184);bool night=Data.S.Style==2||(Data.S.Style==0&&(DateTime.Now.Hour<6||DateTime.Now.Hour>=18));
 var art=new Canvas{Width=356,Height=184,Clip=new RectangleGeometry(new Rect(0,0,356,184),30,30)};w.Put(art,0,0);
 var glow=new RadialGradientBrush(U.Col(night?"#72A5CEFF":"#62A1DFFF"),Colors.Transparent){GradientOrigin=new Point(.79,.36),Center=new Point(.79,.36),RadiusX=.59,RadiusY=.86};
 U.Add(art,new Rectangle{Fill=glow},0,0,356,184);
 if(night){U.Add(art,Shape("M 300,27 A 30,30 0 1 0 328,68 A 30,30 0 0 1 300,27 Z",U.Grad("#FFFFFFFF","#FFFDF3CF")),0,0);
 foreach(var star in new[]{new Point(246,46),new Point(266,24),new Point(320,41),new Point(223,77),new Point(282,87)})U.Add(art,Shape("M 0,-5 Q 0,-1 4,0 Q 0,1 0,5 Q 0,1 -4,0 Q 0,-1 0,-5",Brushes.White),star.X,star.Y);}
 else{U.Add(art,Ball(81,U.B("#58FFFADE")),249,15);U.Add(art,Ball(60,U.Grad("#FFFFF6BD","#FFFFAD59",88)),259,25);}
 U.Add(art,Shape("M 75,184 C 130,158 193,169 245,115 C 276,82 326,100 356,60 L 356,185 Z",U.Grad("#307AC5FD","#A28FA3F3",36)),0,0);
 U.Add(art,Shape("M 84,185 C 190,185 177,117 267,138 C 315,144 335,94 357,85 L 357,185 Z",U.Grad("#09A7CBFF","#BF588FE8",23)),0,0);
 U.Add(art,Shape("M -2,157 C 125,128 180,209 294,151 C 317,138 352,132 357,132 L 357,186 L -2,186 Z",U.Grad("#61ADDFFF","#D29684E6",9)),0,0);
 var t=U.Text("",65,"#172644",false,U.Display);t.FontWeight=FontWeight.FromOpenTypeWeight(350);System.Windows.Documents.Typography.SetNumeralAlignment(t,FontNumeralAlignment.Tabular);var date=U.Text("",14.5,"#283950",true);
 w.Put(t,22,23,224,89);w.Put(date,29,116,240,27);
 w.Tick=now=>{t.Text=now.ToString("HH:mm");date.Text=now.ToString("M 月 d 日    dddd",cn);if(Data.S.Style==0&&night!=(now.Hour<6||now.Hour>=18))Clock(w);};}
 static void Places(Pane w){w.Init(356,116);
 string[] labels={"此电脑","下载","桌面","回收站"};
 string[] links={"shell:MyComputerFolder","shell:Downloads","shell:Desktop","shell:RecycleBinFolder"};
 for(int i=0;i<4;i++){string dest=links[i];var cell=new Canvas{Width=76,Height=86};
 U.Add(cell,Marks.Place(i),16,2,44,44);
 var t=U.Text(labels[i],13,U.Ink);t.TextAlignment=TextAlignment.Center;U.Add(cell,t,0,51,76,21);
 w.Put(U.Click(cell,()=>Data.Open(dest),labels[i]+"  ·  拖动外侧空白移动组件","#01FFFFFF",18,"#62FFFFFF"),17+82*i,15,76,86);}}
}

