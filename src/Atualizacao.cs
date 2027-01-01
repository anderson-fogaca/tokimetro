// Aviso de versão nova (opcional, desligado por padrão): consulta o Release público no GitHub.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Tokimetro
{
    public static class Atualizacao
    {
        const string Api = "https://api.github.com/repos/anderson-fogaca/tokimetro/releases/latest";
        // Endereço fixo: nada vindo da resposta é aberto.
        public const string Pagina = "https://github.com/anderson-fogaca/tokimetro/releases/latest";

        // Devolve "x.y.z" só quando a resposta traz uma versão maior que a atual.
        public static string VersaoNova(string json, Version atual)
        {
            try
            {
                IDictionary<string, object> o =
                    new JavaScriptSerializer().DeserializeObject(json) as IDictionary<string, object>;
                object tag;
                if (o == null || !o.TryGetValue("tag_name", out tag)) return null;
                Match m = Regex.Match(tag as string ?? "", @"^v?(\d{1,4}\.\d{1,4}\.\d{1,4})$");
                if (!m.Success) return null;
                Version nova = new Version(m.Groups[1].Value);
                return nova > new Version(atual.Major, atual.Minor, Math.Max(0, atual.Build)) ? m.Groups[1].Value : null;
            }
            catch (Exception) { return null; }
        }

        public static string Consultar(Version atual)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;    // TLS 1.2
                HttpWebRequest r = (HttpWebRequest)WebRequest.Create(Api);
                r.UserAgent = "Tokimetro";
                r.Timeout = 15000;
                using (WebResponse resposta = r.GetResponse())
                using (StreamReader leitor = new StreamReader(resposta.GetResponseStream()))
                    return VersaoNova(leitor.ReadToEnd(), atual);
            }
            catch (Exception) { return null; }    // sem rede: tenta no dia seguinte
        }
    }
}
