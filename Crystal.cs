using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Collections.Generic;

// Single clipped system backdrop in the centre with a thin, clear lip at its edge.
static class Crystal{
 static Brush Band(double angle,params string[] stops){
 var gradient=U.Grad(stops[0],stops[stops.Length-1],angle);
 gradient.GradientStops.Clear();
 for(int i=0;i<stops.Length;i++)gradient.GradientStops.Add(new GradientStop(U.Col(stops[i]),(double)i/(stops.Length-1)));
 gradient.Freeze();return gradient;}
 static Border Ring(double r,double inset,double thickness,Brush ink){
 return new Border{IsHitTestVisible=false,BorderBrush=ink,Margin=new Thickness(inset),CornerRadius=new CornerRadius(r-inset-thickness*.5),BorderThickness=new Thickness(thickness)};}
 static RadialGradientBrush Spot(string color,double w,double h,double x,double y){
 return new RadialGradientBrush(U.Col(color),U.Col("#00FFFFFF")){RadiusX=w,RadiusY=h,Center=new Point(x,y),GradientOrigin=new Point(x,y)};}
 public static UIElement PaneFace(Pane w){
 const double r=30;
 var content=w.C;var g=new Grid{Width=w.W,Height=w.H};
 // Match WPF and compositor radii. Paint the contact shadow outside only.
 var contact=Ring(r,0,.9,U.B("#44222139"));
 contact.Effect=new DropShadowEffect{Color=U.Col("#1A1230"),Opacity=.62,ShadowDepth=2.8,Direction=270,BlurRadius=11};
 g.Children.Add(contact);
 var surface=new Grid{Clip=new RectangleGeometry(new Rect(0,0,w.W,w.H),r,r)};
 g.Children.Add(surface);
 int tint=Data.S.Tint;
 Brush fill=tint==0?Band(64,"#51FFFFFF","#25F1F8FF","#24FFFFFF","#37E2EFFF"):
 tint==2?Band(64,"#BDFFFFFF","#8AF1F6FF","#88F4F9FF","#A6FFFFFF"):
 Band(64,"#7DFFFFFF","#4BEDF4FF","#54FAFFFF","#61EDF7FF");
 surface.Background=fill;
 surface.Children.Add(new Rectangle{Fill=Spot("#3FFFFFFF",.86,.68,.12,-.22),IsHitTestVisible=false});
 surface.Children.Add(content);

 surface.Children.Add(Ring(r,0,.89,Band(43,"#F6FFFFFF","#A0FFFFFF","#4AFFFFFF","#42FFFFFF","#B3FFFFFF","#EFFFFFFF")));

 return g;}
 public static FrameworkElement Frame(Pane w){
 var full=new Canvas{Width=w.Width,Height=w.Height,Background=Brushes.Transparent,ClipToBounds=true};
 var glass=new Viewbox{Child=PaneFace(w),Stretch=Stretch.Fill};
 U.Add(full,glass,w.Pad,w.Cap,w.BodyWidth,w.BodyHeight);
 return w.Tilt.Wrap(w,full);}
}

