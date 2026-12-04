using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;

namespace MillformSw
{
    public static class MeshExport
    {
        public static string ExportActive(ISldWorks swApp)
        {
            ModelDoc2 model = (ModelDoc2)swApp.ActiveDoc;
            if (model == null) throw new InvalidOperationException("Oppna en part.");
            string dir = Path.Combine(Path.GetTempPath(), "MillformJob");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            var bodies = Collect(model);
            if (bodies.Count == 0) throw new InvalidOperationException("Inga kroppar.");
            var json = new StringBuilder();
            json.Append("{\"bodies\":[");
            for (int i = 0; i < bodies.Count; i++)
            {
                string file = "body" + i + ".stl";
                WriteStl(bodies[i].Body, Path.Combine(dir, file));
                if (i > 0) json.Append(',');
                json.Append("{\"name\":\"").Append(Esc(bodies[i].Name)).Append("\",\"file\":\"").Append(file).Append("\"}");
            }
            json.Append("]}");
            File.WriteAllText(Path.Combine(dir, "job.json"), json.ToString());
            return dir;
        }

        private static List<NamedBody> Collect(ModelDoc2 model)
        {
            var list = new List<NamedBody>();
            int kind = model.GetType();
            if (kind == (int)swDocumentTypes_e.swDocPART)
            {
                object[] arr = (object[])((PartDoc)model).GetBodies2((int)swBodyType_e.swSolidBody, true);
                if (arr == null) return list;
                foreach (object item in arr)
                {
                    IBody2 body = (IBody2)item;
                    list.Add(new NamedBody { Name = body.Name, Body = body });
                }
            }
            else if (kind == (int)swDocumentTypes_e.swDocASSEMBLY)
            {
                object[] comps = (object[])((AssemblyDoc)model).GetComponents(false);
                if (comps == null) return list;
                foreach (object item in comps)
                {
                    Component2 comp = (Component2)item;
                    if (comp.GetSuppression() != (int)swComponentSuppressionState_e.swComponentResolved) continue;
                    object[] arr = (object[])comp.GetBodies2((int)swBodyType_e.swSolidBody);
                    if (arr == null) continue;
                    foreach (object raw in arr)
                    {
                        IBody2 body = (IBody2)raw;
                        list.Add(new NamedBody { Name = comp.Name2 + " " + body.Name, Body = body });
                    }
                }
            }
            return list;
        }

        private static void WriteStl(IBody2 body, string path)
        {
            object[] faces = (object[])body.GetFaces();
            Tessellation tess = (Tessellation)body.GetTessellation(faces);
            tess.MaxFacetWidth = 0.003;
            tess.NeedFaceFacetMap = true;
            tess.Tessellate();
            var tris = new List<float>();
            if (faces != null)
            {
                foreach (object faceObj in faces)
                {
                    int[] facetIds = (int[])tess.GetFaceFacets(faceObj);
                    if (facetIds == null) continue;
                    foreach (int facetId in facetIds)
                    {
                        int[] fins = (int[])tess.GetFacetFins(facetId);
                        if (fins == null || fins.Length < 3) continue;
                        float[] tri = new float[9];
                        for (int i = 0; i < 3; i++)
                        {
                            int[] verts = (int[])tess.GetFinVertices(fins[i]);
                            double[] p = (double[])tess.GetVertexPoint(verts[0]);
                            tri[i * 3] = (float)(p[0] * 1000.0);
                            tri[i * 3 + 1] = (float)(p[1] * 1000.0);
                            tri[i * 3 + 2] = (float)(p[2] * 1000.0);
                        }
                        tris.AddRange(tri);
                    }
                }
            }
            using (var stream = File.Create(path))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new byte[80]);
                writer.Write((uint)(tris.Count / 9));
                for (int i = 0; i < tris.Count; i += 9)
                {
                    writer.Write(0f); writer.Write(0f); writer.Write(0f);
                    for (int k = 0; k < 9; k++) writer.Write(tris[i + k]);
                    writer.Write((ushort)0);
                }
            }
        }

        private static string Esc(string value)
        {
            return (value ?? "Kropp").Replace("\\", "\\\\").Replace("\"", "'");
        }

        private class NamedBody
        {
            public string Name;
            public IBody2 Body;
        }
    }
}
