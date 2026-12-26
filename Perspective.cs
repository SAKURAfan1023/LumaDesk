using System;
using System.Collections.Generic;

using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

using System.Windows.Media.Media3D;

using M=System.Numerics.Matrix4x4;

sealed class Perspective{
 MatrixTransform3D plane; double focal;
 const double Rad=Math.PI/180;

 static readonly bool gpu=(RenderCapability.Tier>>16)>0;
 static bool Enabled{get{return Data.S.Depth>0 && gpu;}}
 public FrameworkElement Wrap(Pane w,FrameworkElement face){
 plane=null;
 if(!Enabled)return face;
 double x=w.Width*.5,y=w.Height*.5;
 focal=Desk.Work.Width*.55;
 var v=new Viewport3D{Width=w.Width,Height=w.Height,ClipToBounds=true,Camera=new PerspectiveCamera(new Point3D(0,0,focal),new Vector3D(0,0,-1),new Vector3D(0,1,0),2*Math.Atan(x/focal)/Rad){NearPlaneDistance=1,FarPlaneDistance=focal*2}};
 var mesh=new MeshGeometry3D{
 Positions=new Point3DCollection{new Point3D(-x,y,0),new Point3D(x,y,0),new Point3D(x,-y,0),new Point3D(-x,-y,0)},
 TextureCoordinates=new PointCollection{new Point(0,0),new Point(1,0),new Point(1,1),new Point(0,1)},
 TriangleIndices=new Int32Collection{0,3,2,2,1,0}};
 mesh.Freeze();
 var material=new DiffuseMaterial(Brushes.White);
 Viewport2DVisual3D.SetIsVisualHostMaterial(material,true);
 plane=new MatrixTransform3D();
 var view=new Viewport2DVisual3D{Geometry=mesh,Material=material,Visual=face,Transform=plane,CacheMode=new BitmapCache(1.7)};
 v.Children.Add(new ModelVisual3D{Content=new AmbientLight(Colors.White)});
 v.Children.Add(view);
 Layout(w);
 return v;
 }


 // Use the very same projective mapping for DWM and the interactive WPF surface.
 public void Project(Pane w,double x,double y,double dpi,Windows.UI.Composition.SpriteVisual surface){
 if(plane==null){surface.TransformMatrix=M.Identity;return;}
 var m=plane.Matrix;
 float cx=(float)((w.Width*.5-x)*dpi),cy=(float)((w.Height*.5-y)*dpi);
 var local=M.Identity;
 local.M11=(float)m.M11;local.M12=-(float)m.M12;local.M13=(float)m.M13;
 local.M41=(float)(m.OffsetX*dpi);local.M42=(float)(-m.OffsetY*dpi);local.M43=(float)(m.OffsetZ*dpi);
 var proj=M.Identity;proj.M34=(float)(-1/(focal*dpi));
 surface.TransformMatrix=M.CreateTranslation(-cx,-cy,0)*local*proj*M.CreateTranslation(cx,cy,0);
 }
 // One static plane for each side, recalculated only when the layout changes.
 sealed class Column{
 public readonly int sign;
 public double k;
 double reach;
 public Column(int side){sign=side;}
 public void Reset(){reach=0;}
 public void Include(Pane w,Rect area){
 reach=Math.Max(reach,sign>0?w.X+w.BodyWidth-area.Left:area.Right-w.X);
 }
 public void Fit(Rect area){
 double half=area.Width*.5;
 double limit=Math.Min(.275/half,.126/Math.Max(1,reach));
 double widthError=reach*Math.Max(0,reach-half*.35);
 if(widthError>0)limit=Math.Min(limit,(Pane.MarginX-10)/widthError);
 k=limit*(Data.S.Depth==2?1:.57);
 }
 }
 static readonly Column left=new Column(1),right=new Column(-1);
 static Column Side(Pane w,Rect area){return w.X+.5*w.BodyWidth<area.Left+area.Width*.5?left:right;}
 public void Layout(Pane w){
 if(plane==null||double.IsNaN(w.Left)||double.IsNaN(w.Top))return;
 var a=Desk.Work;var group=Side(w,a);
 // In desktop space, let u be the distance to the outer edge. Both axes use
 // the same depth divisor 1+k*u, with a horizon shared by every pane.
 double ox=w.Left+w.Width*.5,oy=w.Top+w.Height*.5;
 double h=a.Top+a.Height*.5,edge=group.sign>0?a.Left:a.Right;
 double q=ox-edge,v=oy-h,k=group.k*group.sign;
 double stretch=group.k*a.Width*.175;
 double sx=stretch-k*q,sy=k*v;
 var m=Matrix3D.Identity;
 m.M11=1+sx;m.M12=sy;m.M13=-focal*k;
 m.OffsetX=q*sx;m.OffsetY=q*sy;m.OffsetZ=-focal*k*q;
 if(plane.Matrix==m)return;
 plane.Matrix=m;Backdrop.UpdateView(w);
 }
 public static void Arrange(Dictionary<string,Pane> panes){
 if(!Enabled)return;
 var area=Desk.Work;left.Reset();right.Reset();
 foreach(var w in panes.Values)Side(w,area).Include(w,area);
 left.Fit(area);right.Fit(area);
 foreach(var w in panes.Values)w.Tilt.Layout(w);
 }
 // QA uses only this program's own rendered panes, on a neutral sample background.
 public static void CheckColumns(Dictionary<string,Pane> panes,string folder){
 var r=Desk.Work;var view=new Canvas{Width=r.Width,Height=r.Height,Background=U.Grad("#91ABD4","#EDD6C8",26)};
 var wash=new RadialGradientBrush(U.Col("#E0E7EBFF"),Colors.Transparent){RadiusX=.55,RadiusY=.75,Center=new Point(.28,.25),GradientOrigin=new Point(.28,.25)};
 U.Add(view,new System.Windows.Shapes.Rectangle{Fill=wash},0,0,r.Width,r.Height);
 foreach(var w in panes.Values){
 var plate=new Image{Source=Catalog.Load(System.IO.Path.Combine(folder,w.Id+".png"),(int)w.Width),Stretch=Stretch.Fill};
 RenderOptions.SetBitmapScalingMode(plate,BitmapScalingMode.HighQuality);
 U.Add(view,plate,w.Left-r.Left,w.Top-r.Top,w.Width,w.Height);}
 double scale=Math.Min(1,1600/r.Width);var size=new Size(scale*r.Width,scale*r.Height);
 var v=new Viewbox{Child=view,Width=size.Width,Height=size.Height,Stretch=Stretch.Fill};
 v.Measure(size);v.Arrange(new Rect(size));v.UpdateLayout();U.Snap(v,System.IO.Path.Combine(folder,"columns.png"));
 if(!Enabled)return;
 var checks=new List<string>();
 foreach(var w in panes.Values){
 var c=Side(w,r);var m=w.Tilt.plane.Matrix;
 double maxDiff=0;
 foreach(double x in new[]{w.X,w.X+w.BodyWidth})foreach(double y in new[]{w.Y,w.Y+w.BodyHeight}){
 double ox=w.Left+w.Width/2,oy=w.Top+w.Height/2;
 var vertex=m.Transform(new Point3D(x-ox,oy-y,0));double d=1-vertex.Z/w.Tilt.focal;
 double edge=c.sign>0?r.Left:r.Right;double u=c.sign*(x-edge);double horizon=r.Top+r.Height/2;
 double xError=ox+vertex.X/d-(edge+(x-edge)*(1+r.Width*.175*c.k)/(1+c.k*u));
 double yError=oy-vertex.Y/d-(horizon+(y-horizon)/(1+c.k*u));
 maxDiff=Math.Max(maxDiff,Math.Abs(xError)+Math.Abs(yError));}
 checks.Add(w.Id+" k="+c.k+" projection error "+maxDiff.ToString("F6"));}
 foreach(var w in panes.Values){
 var side=Side(w,r);var before=w.Tilt.plane.Matrix;
 Arrange(panes);
 double slope=-before.M13/w.Tilt.focal;
 checks.Add(w.Id+" fixed="+(before==w.Tilt.plane.Matrix)+" slope="+slope+" shared="+(Math.Abs(slope-side.k*side.sign)<1e-10));}
 Arrange(panes);System.IO.File.WriteAllLines(System.IO.Path.Combine(folder,"projection.txt"),checks);}


}









