using UnityEngine;
using UnityEngine.UI;

namespace Empire.UI
{
    /// <summary>Ícones vetoriais do EmpireOS, em uma grade de 24 unidades.</summary>
    internal sealed class OsGlyph : MaskableGraphic
    {
        public int Symbol { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            float unit=Mathf.Min(r.width,r.height)/24f;
            Vector2 Point(float x,float y) => r.center+new Vector2(x-12,12-y)*unit;
            void Line(float x,float y,float u,float v)
            {
                var a=Point(x,y);
                var b=Point(u,v);
                var extension=(b-a).normalized*.68f*unit;
                FinancialPlotGraphic.Stroke(mesh,a-extension,b+extension,1.65f*unit,color);
            }
            void Box(float x,float y,float width,float height)
            {
                Line(x,y,x+width,y);
                Line(x+width,y,x+width,y+height);
                Line(x+width,y+height,x,y+height);
                Line(x,y+height,x,y);
            }
            void Circle(float x,float y,float radius)
            {
                for(int i=0;i<16;i++)
                {
                    float a=i*Mathf.PI/8, b=(i+1)*Mathf.PI/8;
                    Line(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,
                         x+Mathf.Cos(b)*radius,y+Mathf.Sin(b)*radius);
                }
            }
            switch(Symbol)
            {
                case 0:
                    Box(3,3,7,7); Box(14,3,7,7); Box(3,14,7,7); Box(14,14,7,7);
                    break;
                case 1:
                    Box(3,5,18,14); Line(3,9,21,9); Line(6,15,11,15);
                    break;
                case 2:
                    Line(3,7,12,2); Line(12,2,21,7); Line(21,7,12,12); Line(12,12,3,7);
                    Line(3,7,3,17); Line(3,17,12,22); Line(12,22,21,17); Line(21,17,21,7);
                    Line(12,12,12,22); Line(7.5f,4.5f,16.5f,9.5f);
                    break;
                case 3:
                    Line(3,20,21,20); Box(4,13,3,7); Box(10,9,3,11); Box(16,4,3,16);
                    break;
                case 4:
                    Circle(9,7,3.5f); Line(2,20,2,17); Line(2,17,5,14); Line(5,14,13,14);
                    Line(13,14,16,17); Line(16,17,16,20); Line(16,4,19,7); Line(19,7,16,10);
                    Line(18,14,21,17); Line(21,17,21,20);
                    break;
                case 5:
                    Line(12,2,21,6); Line(21,6,20,15); Line(20,15,12,22); Line(12,22,4,15);
                    Line(4,15,3,6); Line(3,6,12,2); Line(8,11,11,14); Line(11,14,16,9);
                    break;
                case 6:
                    Line(2,18,9,11); Line(9,11,13,15); Line(13,15,22,6);
                    Line(16,6,22,6); Line(22,6,22,12);
                    break;
                case 7:
                    Line(3,19,3,10); Line(3,10,12,3); Line(12,3,21,10); Line(21,10,21,19);
                    Line(8,19,8,12); Line(12,19,12,9); Line(16,19,16,12); Line(3,22,21,22);
                    break;
                case 8:
                    Line(12,4,12,20); Line(4,12,20,12);
                    break;
                case 9:
                    Line(2,10,21,3); Line(21,3,14,21); Line(14,21,10,14);
                    Line(10,14,2,10); Line(10,14,21,3);
                    break;
                case 10:
                    Box(3,3,18,18); Box(8,3,8,6); Box(7,14,10,7);
                    break;
            }
        }
    }
}
