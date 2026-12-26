using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

sealed class Activity {
    public const double Height=266;
    const double Size=76, Width=10, Center=Size/2, Radius=(Size-Width)/2;
    static readonly string[] labels={"CPU","GPU","内存"};
    static readonly string[] colors={"#2779F6","#735FEA","#159D8A"};
    readonly Gauge[] gauges=new Gauge[3];
    internal sealed class Gauge {
        readonly TextBlock number;
        readonly Arc arc;
        int last=-2;
        public Gauge(Canvas row,double x,double y,string color){
            var ring=new Grid{IsHitTestVisible=false};
            ring.Children.Add(new Ellipse{Stroke=U.B("#151A315B"),StrokeThickness=Width});
            arc=new Arc(color);ring.Children.Add(arc);
            number=U.Center(U.Text("—",17,U.Ink,true,U.Display));
            ring.Children.Add(number);
            U.Add(row,ring,x,y,Size,Size);
        }
        public void Set(int load,bool approximate,string color=null){
            string value=load<0?"—":(approximate?"约":"")+load+"%";
            if(number.Text!=value){
                number.FontSize=approximate?(load==100?13:14.5):17;
                number.Text=value;
            }
            if(load==last)return;
            bool animate=last>=0&&load>=0&&(!Data.QA||Desk.Lab);
            if(color!=null){
                arc.SetColor(color,animate);
                number.Foreground=load==0?U.B(color):U.B(U.Ink);
            }
            last=load;arc.Show(Math.Max(0,load),animate);
        }
    }
    void Build(Pane w,int i){
        double x=31+109*i;
        gauges[i]=new Gauge(w.C,x,24,colors[i]);
        var label=U.Text(labels[i],13,U.Muted,true);
        label.TextAlignment=TextAlignment.Center;
        w.Put(label,x-10,107,96,22);
    }
    // Animate only the painted arc. A change does not need to remeasure the card.
    sealed class Arc : FrameworkElement {
        static readonly DependencyProperty LevelProperty=DependencyProperty.Register(
            "Level",typeof(double),typeof(Arc),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
        readonly Pen pen;
        string shade;
        public Arc(string color){
            shade=color;
            pen=new Pen(new SolidColorBrush(U.Col(color)),Activity.Width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        }
        public void SetColor(string color,bool animate){
            if(color==shade)return;
            shade=color;
            var brush=(SolidColorBrush)pen.Brush;
            var from=brush.Color;
            brush.Color=U.Col(color);
            if(animate){
                var change=new ColorAnimation(from,brush.Color,TimeSpan.FromMilliseconds(460)){
                    FillBehavior=FillBehavior.Stop,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
                Timeline.SetDesiredFrameRate(change,30);
                brush.BeginAnimation(SolidColorBrush.ColorProperty,change);
            }else brush.BeginAnimation(SolidColorBrush.ColorProperty,null);
            InvalidateVisual();
        }
        public double Level{get{return (double)GetValue(LevelProperty);}}
        public void Show(double target,bool animate){
            double from=Level;
            SetValue(LevelProperty,target);
            if(!animate||from==target){
                BeginAnimation(LevelProperty,null);
                return;
            }
            var motion=new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(460)){
                EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut},FillBehavior=FillBehavior.Stop};
            Timeline.SetDesiredFrameRate(motion,30);
            BeginAnimation(LevelProperty,motion,HandoffBehavior.SnapshotAndReplace);
        }
        protected override void OnRender(DrawingContext dc){
            double level=Level;
            if(level<=0)return;
            if(level<1)dc.PushOpacity(level);
            dc.DrawGeometry(null,pen,Sweep(level));
            if(level<1)dc.Pop();
        }
    }
    static Geometry Sweep(double load){
        if(load<=0)return Geometry.Empty;
        if(load>=100)return new EllipseGeometry(new Point(Center,Center),Radius,Radius);
        // Account for the two rounded ends so nearly full rings retain a visible gap.
        double cap=Math.Asin(Width/(2*Radius));
        double span=2*Math.PI*load/100;
        double angle=Math.Max(.001,span-2*cap);
        double start=(span-angle)*.5,end=start+angle;
        var path=new StreamGeometry();
        using(var pen=path.Open()){
            pen.BeginFigure(new Point(Center+Radius*Math.Sin(start),Center-Radius*Math.Cos(start)),false,false);
            pen.ArcTo(new Point(Center+Radius*Math.Sin(end),Center-Radius*Math.Cos(end)),
                new Size(Radius,Radius),0,angle>Math.PI,SweepDirection.Clockwise,true,false);
        }
        path.Freeze();return path;
    }
    void Set(int i,int load){gauges[i].Set(load,false);}
    void Update(){Set(0,Stats.Cpu);Set(1,Stats.Gpu);Set(2,Stats.Ram);}
    public static void Paint(Pane w){
        var a=new Activity();
        w.Init(356,Height);

        for(int i=0;i<3;i++)a.Build(w,i);
        var battery=new BatteryCard(w,142);
        w.C.Tag=a;
        w.Tick=now=>{a.Update();battery.Update();};
    }
    public static void Preview(string root,Dictionary<string,Pane> panes){
        if(!Data.QA||!panes.ContainsKey("system"))return;
        var w=panes["system"];var a=(Activity)w.C.Tag;
        a.Set(0,0);a.Set(1,100);a.Set(2,-1);
        w.UpdateLayout();
        U.Snap((FrameworkElement)w.Content,System.IO.Path.Combine(root,"dial-limits.png"));
        a.Set(0,3);a.Set(1,50);a.Set(2,99);
        w.UpdateLayout();
        U.Snap((FrameworkElement)w.Content,System.IO.Path.Combine(root,"ring-check.png"));
        a.Update();w.UpdateLayout();
    }
}





