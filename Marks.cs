using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

static class Marks {
 // Artwork uses a 100-unit grid. Shadows are separate so symbols stay vector-sharp.
 const string tile="M50 0 C69 0 79 0 86 4 Q96 9 98.4 22 C100 29 100 39 100 50 C100 69 100 79 96 86 Q91 96 78 98.4 C71 100 61 100 50 100 C31 100 21 100 14 96 Q4 91 1.6 78 C0 71 0 61 0 50 C0 31 0 21 4 14 Q9 4 22 1.6 C29 0 39 0 50 0Z";
 static readonly Geometry shape=Geometry.Parse(tile);
 static readonly Dictionary<string,DrawingImage> cache=new Dictionary<string,DrawingImage>();
 static Pen Pen(Brush b,double width){return new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};}
 static void Fill(DrawingContext d,string path,Brush b){d.DrawGeometry(b,null,Geometry.Parse(path));}
 static void Line(DrawingContext d,string path,Brush b,double w){d.DrawGeometry(null,Pen(b,w),Geometry.Parse(path));}
 static void Dot(DrawingContext d,double x,double y,double r,Brush b){d.DrawEllipse(b,null,new Point(x,y),r,r);}
 static void Box(DrawingContext d,Brush b,double x,double y,double w,double h,double r){d.DrawRoundedRectangle(b,null,new Rect(x,y,w,h),r,r);}
 static Brush G(string a,string b,double deg=85){return U.Grad(a,b,deg);}
 static Brush B(string a){return U.B(a);}
 static readonly Brush White=Brushes.White, porcelain=G("#FFFFFF","#E7EBF2"), navy=G("#14325F","#081024");
 static void Base(DrawingContext d,Brush brush){d.DrawGeometry(brush,null,shape);}
 public static FrameworkElement App(Item item){
 var root=new Grid{Width=52,Height=52};
 DrawingImage img;
 if(!cache.TryGetValue(item.Key,out img)){
 var g=new DrawingGroup();
 using(var d=g.Open()){
 d.PushClip(shape);
 {
 Base(d,porcelain);
 if(item.Img!=null){
 double aspect=item.Img.Width/Math.Max(1,item.Img.Height);
 double w=78*Math.Min(1,aspect),h=78/Math.Max(1,aspect);
 if(item.Game!=""){w=102*Math.Max(1,aspect);h=102/Math.Min(1,aspect);}
 d.DrawImage(item.Img,new Rect(50-w/2,50-h/2,w,h));}
 else Line(d,"M31 23 H58 L72 37 V77 H31Z M58 23 V38 H72",B("#556985"),4);}
 d.DrawGeometry(null,Pen(G("#ADFFFFFF","#40264262",77),2.2),shape);
 d.Pop();}
 img=new DrawingImage(g);img.Freeze();cache[item.Key]=img;}
 var shade=new System.Windows.Shapes.Path{Data=shape,Stretch=Stretch.Fill,Fill=B("#581B2741"),Margin=new Thickness(1.5,2,1.5,.5)};
 U.Shadow(shade,6.5,2.6,.68);root.Children.Add(shade);
 var icon=new Image{Source=img,Stretch=Stretch.Fill};RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
 root.Children.Add(icon);return root;}


 public static FrameworkElement Place(int i){
 var g=new DrawingGroup();using(var d=g.Open()){
 d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,100,100));
 switch(i){
 case 0:
 Fill(d,"M40 69 H60 L64 88 H36 Z",G("#8A90A3","#E4E6F1"));
 Box(d,G("#F6F8FE","#919CB2"),29,87,42,5,2);
 Box(d,G("#414353","#151520"),3,10,94,67,8);
 Box(d,G("#55E3FF","#4441C5",32),7,14,86,59,4);
 d.PushClip(new RectangleGeometry(new Rect(7,14,86,59),4,4));
 Fill(d,"M-2,63 Q47,53 58,9 L100 5 L106 75 H-2Z",G("#136DFB","#5458EB",65));
 Fill(d,"M-4 34 Q37 35 57 61 T99 64 V78 H-4Z",G("#AEF5FF","#2B7CFF",71));
 Fill(d,"M28 79 Q69 61 65 42 T100 1 V86Z",G("#FAABFE","#844BF5",66));d.Pop();break;
 case 1:
 Dot(d,50,51,43,G("#77DBFF","#0C69F8"));
 d.DrawEllipse(null,Pen(G("#DCFFFFFF","#20FFFFFF"),2),new Point(50,51),42,42);
 Line(d,"M50 26 V70 M30 51 L50 71 70 51",White,8);break;
 case 2:
 Fill(d,"M4,23 Q4,15 12,15 H36 Q40,15 43,18 L49 24 H87 Q96 24 96 33 V74 Q96 85 86 85 H15 Q4,85 4,75Z",G("#50BAFD","#076ADE"));
 Box(d,White,10,30,80,39,5);
 Box(d,G("#92EAFF","#28A0F4"),3,34,94,52,9);
 Box(d,B("#80FFFFFF"),9,34,82,1.6,.8);
 Line(d,"M58 71 H83",B("#85FFFFFF"),2);break;
 case 3:
 Fill(d,"M17 24 H83 L77 80 Q76 92 50 92 Q24 92 23 80Z",G("#FAFEFF","#99A5BC",6));
 d.DrawEllipse(G("#A0ABB8","#F6F9FF"),null,new Point(50,24),33,7);
 Fill(d,"M20 28 L31 11 54 19 68 7 80 28Z",G("#EDF4FF","#98B3CD",46));
 d.DrawEllipse(null,Pen(White,3),new Point(50,24),33,7);
 for(int k=-2;k<=2;k++){double x=50+k*11;var p=new Point(x,39);
 d.DrawLine(Pen(B("#90566B86"),4.6),p,new Point(50+k*9,77-Math.Abs(k)));}
 break;
 }}
 var img=new DrawingImage(g);img.Freeze();return new Image{Source=img,Stretch=Stretch.Uniform};}
 public static FrameworkElement Symbol(string code,double size,string color){
 var g=new DrawingGroup();var ink=B(color);double s=1.9;
 using(var d=g.Open()){
 d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
 switch(code){
 case "\uE721":d.DrawEllipse(null,Pen(ink,2.1),new Point(10,10),7.6,7.6);Line(d,"M15.6,15.6 L21.5,21.5",ink,2.4);break;
 case "\uE710":Line(d,"M12 3 V21 M3 12 H21",ink,2.15);break;
 case "\uE711":Line(d,"M5 5 L19 19 M19 5 L5 19",ink,2.2);break;
 case "\uE73E":Line(d,"M3 12 L9 18 21 5",ink,2.35);break;
 case "\uE713":
 Line(d,"M2 6 H22 M2 12 H22 M2 18 H22",ink,1.7);
 foreach(var p in new[]{new Point(8,6),new Point(16,12),new Point(10,18)}){Dot(d,p.X,p.Y,2.8,ink);Dot(d,p.X,p.Y,1.15,White);}break;
 case "\uE76B":Line(d,"M16.2,3 L7,12 16.2,21",ink,2.8);break;
 case "\uE76C":Line(d,"M8,3 L17.2,12 8,21",ink,2.8);break;
 case "\uE712":for(int j=0;j<3;j++)Dot(d,4+8*j,12,2,ink);break;
 case "\uE7FC":
 Fill(d,"M12 6 C14 6 15 5 17 5 Q21 5 22 11 L23 16 C24 21 20 22 17 18 L15 16 H9 L7 18 C4 22 0 21 1 16 L2 11 Q3 5 7 5 C9 5 10 6 12 6Z",ink);
 Line(d,"M5.2 11 H10 M7.6 8.6 V13.4",White,1.5);Dot(d,15.5,12,1.1,White);Dot(d,18.3,9.4,1.1,White);break;
 case "\uE9D9":
 d.DrawRoundedRectangle(null,Pen(ink,1.9),new Rect(1.5,2.5,21,19),5,5);
 Line(d,"M2 12 H6 L9 7 13 17 16 12 H22",ink,1.9);break;
 case "\uE823":
 d.DrawEllipse(null,Pen(ink,1.9),new Point(12,12),10,10);
 Line(d,"M12 6 V12 L16.5 15",ink,s);break;

 case "\uE71D":for(int j=0;j<4;j++)Box(d,ink,2+11*(j%2),2+11*(j/2),9,9,2.7);break;

 default:return U.Text(code,size,color,false,"Segoe Fluent Icons");
 }}
 var image=new DrawingImage(g);image.Freeze();return U.Center(new Image{Width=size,Height=size,Source=image,Stretch=Stretch.Uniform});}
}

