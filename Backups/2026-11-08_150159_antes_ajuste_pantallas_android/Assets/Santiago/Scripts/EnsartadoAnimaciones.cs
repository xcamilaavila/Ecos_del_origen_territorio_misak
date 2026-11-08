using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Santiago.Ensartado
{
    // Driven by the Manager so suspension freezes visuals together with gameplay.
    public sealed class EnsartadoAnimaciones
    {
        [Serializable] public sealed class Ajustes
        {
            [Range(0,10)] public float gradosHileras = 2.5f;
            [Min(0.5f)] public float periodoHileras = 2.4f;
            [Range(0,12)] public float gradosFinal = 4;
            [Min(0.5f)] public float periodoFinal = 3;
            [Range(0,0.2f)] public float amplitudNotas = 0.08f;
            [Min(0.2f)] public float periodoNotas = 0.65f;
            [Range(0,0.4f)] public float amplitudReceptor = 0.22f;
            [Min(0.1f)] public float duracionReceptor = 0.24f;
            [Range(0.4f,2)] public float duracionDestello = 0.9f;
            [Range(0,1)] public float intensidadDestello = 0.7f;
        }
        private sealed class Hilera { public Image Imagen; public Quaternion Rotacion; }
        private sealed class Nota { public Image Imagen; public Vector3 Escala; public float Fase, Velocidad; public bool Activa; }
        private readonly Hilera[][] grupos = new Hilera[3][];
        private readonly Dictionary<Image,Nota> notas = new Dictionary<Image,Nota>();
        private readonly Image[] destellos;
        private readonly Vector3[] escalasDestellos = new Vector3[2];
        private readonly Color[] coloresDestellos = new Color[2];
        private readonly Ajustes ajustes;
        private float tiempo, tiempoDestello;
        private int destelloActivo = -1;
        public EnsartadoAnimaciones(Image[] blancas, Image[] azules, Image[] finales, Image blanco, Image azul, Ajustes ajustes)
        {
            this.ajustes = ajustes;
            Image[][] imagenes = {blancas,azules,finales};
            for(int g=0;g<3;g++)
            {
                grupos[g]=new Hilera[imagenes[g].Length];
                for(int i=0;i<imagenes[g].Length;i++) grupos[g][i]=new Hilera {Imagen=imagenes[g][i],Rotacion=imagenes[g][i].rectTransform.localRotation};
            }
            destellos=new[]{blanco,azul};
            for(int i=0;i<2;i++) if(destellos[i]!=null)
            {
                escalasDestellos[i]=destellos[i].rectTransform.localScale;
                coloresDestellos[i]=destellos[i].color;
                destellos[i].raycastTarget=false;
            }
            CancelarDestellos();
        }
        public void ActivarNota(Image imagen)
        {
            if(!notas.TryGetValue(imagen,out Nota nota))
            {nota=new Nota {Imagen=imagen,Escala=imagen.rectTransform.localScale};notas.Add(imagen,nota);}
            imagen.rectTransform.localScale=nota.Escala;
            nota.Fase=UnityEngine.Random.Range(0f,Mathf.PI*2);
            nota.Velocidad=UnityEngine.Random.Range(0.85f,1.15f);
            nota.Activa=true;
        }
        public void DesactivarNota(Image imagen)
        {
            if(!notas.TryGetValue(imagen,out Nota nota))return;
            nota.Activa=false;imagen.rectTransform.localScale=nota.Escala;
        }
        public void Actualizar(float dt,bool azul,bool final,bool jugando)
        {
            tiempo+=dt;
            Balancear(grupos[0],!azul&&!final,false);Balancear(grupos[1],azul&&!final,false);Balancear(grupos[2],final,true);
            if(jugando)foreach(Nota nota in notas.Values)if(nota.Activa)
            {
                float onda=Mathf.Sin(tiempo*Mathf.PI*2*nota.Velocidad/Mathf.Max(0.2f,ajustes.periodoNotas)+nota.Fase);
                nota.Imagen.rectTransform.localScale=nota.Escala*(1+ajustes.amplitudNotas*onda);
            }
            if(destelloActivo<0)return;
            tiempoDestello+=dt;
            float progreso=Mathf.Clamp01(tiempoDestello/Mathf.Max(0.4f,ajustes.duracionDestello));
            Image imagen=destellos[destelloActivo];
            if(imagen!=null)
            {
                Color color=coloresDestellos[destelloActivo];color.a=Mathf.Sin(Mathf.PI*progreso)*ajustes.intensidadDestello;
                imagen.color=color;imagen.rectTransform.localScale=escalasDestellos[destelloActivo]*(1+0.18f*progreso);
            }
            if(progreso>=1)CancelarDestellos();
        }
        private void Balancear(Hilera[] hileras,bool visible,bool final)
        {
            float grados=final?ajustes.gradosFinal:ajustes.gradosHileras;
            float periodo=Mathf.Max(0.5f,final?ajustes.periodoFinal:ajustes.periodoHileras);
            for(int i=0;i<hileras.Length;i++)
            {
                Hilera hilera=hileras[i];
                float angulo=visible&&(final||hilera.Imagen.fillAmount>0)?Mathf.Sin(tiempo*Mathf.PI*2/periodo+i*0.7f)*grados:0;
                hilera.Imagen.rectTransform.localRotation=hilera.Rotacion*Quaternion.Euler(0,0,angulo);
            }
        }
        public void MostrarDestello(bool azul)
        {
            CancelarDestellos();destelloActivo=azul?1:0;tiempoDestello=0;
            Image imagen=destellos[destelloActivo];if(imagen==null)return;
            Color color=coloresDestellos[destelloActivo];color.a=0;imagen.color=color;imagen.gameObject.SetActive(true);
        }
        public void CancelarDestellos()
        {
            destelloActivo=-1;
            for(int i=0;i<2;i++)
            {
                Image imagen=destellos[i];
                if(imagen==null)continue;
                RectTransform rect=imagen.rectTransform;
                if(rect==null)continue;
                imagen.gameObject.SetActive(false);
                rect.localScale=escalasDestellos[i];
                imagen.color=coloresDestellos[i];
            }
        }
        public void Restaurar()
        {
            // Al descargar la escena, Unity puede destruir el Canvas antes que el Manager.
            foreach(Hilera[] grupo in grupos)foreach(Hilera hilera in grupo)
            {
                if(hilera.Imagen==null)continue;
                RectTransform rect=hilera.Imagen.rectTransform;
                if(rect!=null)rect.localRotation=hilera.Rotacion;
            }
            foreach(Nota nota in notas.Values)
            {
                if(nota.Imagen==null)continue;
                RectTransform rect=nota.Imagen.rectTransform;
                if(rect!=null)rect.localScale=nota.Escala;
            }
            CancelarDestellos();
        }
    }
}
