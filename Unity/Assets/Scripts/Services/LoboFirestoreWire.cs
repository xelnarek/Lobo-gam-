using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Lobo.UnityRuntime
{
    // Small, bounded JSON/Firestore REST codec. No reflection, Unity-specific
    // serializer or external package is required for nested Firestore values.
    public static class LoboFirestoreWire
    {
        public static Dictionary<string,object> ParseObject(string json)
        {
            var value=new Reader(json).Read();
            if(value is Dictionary<string,object> obj)return obj;
            throw new FormatException("Expected JSON object.");
        }
        public static Dictionary<string,object> DocumentFields(string json)
        {
            var root=ParseObject(json);
            return DecodeFields(Map(root,"fields"));
        }
        public static string Json(object value){var b=new StringBuilder();Write(b,value,0);return b.ToString();}
        public static string Fields(Dictionary<string,object> plain)=>Json(EncodeFields(plain));
        public static object Get(Dictionary<string,object> map,string key)=>map!=null&&map.TryGetValue(key,out var v)?v:null;
        private static Dictionary<string,object> Map(Dictionary<string,object> map,string key)=>Get(map,key) as Dictionary<string,object>??new Dictionary<string,object>();
        private static Dictionary<string,object> DecodeFields(Dictionary<string,object> wire)
        {
            var result=new Dictionary<string,object>(StringComparer.Ordinal);
            foreach(var pair in wire)result[pair.Key]=DecodeValue(pair.Value as Dictionary<string,object>??throw new FormatException("Invalid Firestore value."));
            return result;
        }
        private static object DecodeValue(Dictionary<string,object> wire)
        {
            if(wire.ContainsKey("nullValue"))return null;
            if(wire.TryGetValue("stringValue",out var s))return s as string??"";
            if(wire.TryGetValue("booleanValue",out var b))return b is bool flag&&flag;
            if(wire.TryGetValue("integerValue",out var i))return long.Parse(Convert.ToString(i,CultureInfo.InvariantCulture),CultureInfo.InvariantCulture);
            if(wire.TryGetValue("doubleValue",out var d))return Convert.ToDouble(d,CultureInfo.InvariantCulture);
            if(wire.TryGetValue("timestampValue",out var t))return t;
            if(wire.TryGetValue("referenceValue",out var r))return r;
            if(wire.ContainsKey("mapValue"))return DecodeFields(Map(Map(wire,"mapValue"),"fields"));
            if(wire.ContainsKey("arrayValue")){
                var list=new List<object>();var values=Get(Map(wire,"arrayValue"),"values") as List<object>;
                if(values!=null)foreach(var value in values)list.Add(DecodeValue(value as Dictionary<string,object>??throw new FormatException("Invalid array value.")));
                return list;
            }
            // Public room fields we do not use may carry other Firestore types.
            return null;
        }
        private static Dictionary<string,object> EncodeFields(Dictionary<string,object> plain)
        {
            var fields=new Dictionary<string,object>(StringComparer.Ordinal);
            foreach(var pair in plain)fields[pair.Key]=EncodeValue(pair.Value);return fields;
        }
        private static Dictionary<string,object> Val(string key,object value)=>new Dictionary<string,object>{{key,value}};
        private static object EncodeValue(object value)
        {
            if(value==null)return Val("nullValue",null);
            if(value is string s)return Val("stringValue",s);
            if(value is bool b)return Val("booleanValue",b);
            if(value is int||value is long)return Val("integerValue",Convert.ToString(value,CultureInfo.InvariantCulture));
            if(value is float||value is double||value is decimal)return Val("doubleValue",Convert.ToDouble(value,CultureInfo.InvariantCulture));
            if(value is Dictionary<string,object> map)return Val("mapValue",Val("fields",EncodeFields(map)));
            if(value is List<object> list){var values=new List<object>();foreach(var item in list)values.Add(EncodeValue(item));return Val("arrayValue",Val("values",values));}
            throw new FormatException("Unsupported JSON value.");
        }
        private static void Quoted(StringBuilder b,string s){
            b.Append('"');foreach(char c in s){switch(c){case '"':b.Append("\\\"");break;case '\\':b.Append("\\\\");break;case '\n':b.Append("\\n");break;case '\r':b.Append("\\r");break;case '\t':b.Append("\\t");break;case '\b':b.Append("\\b");break;case '\f':b.Append("\\f");break;default:if(c<32)b.Append("\\u").Append(((int)c).ToString("x4",CultureInfo.InvariantCulture));else b.Append(c);break;}}b.Append('"');
        }
        private static void Write(StringBuilder b,object v,int depth){
            if(depth>64)throw new FormatException("JSON nesting too deep.");
            if(v==null){b.Append("null");return;}if(v is string s){Quoted(b,s);return;}if(v is bool flag){b.Append(flag?"true":"false");return;}
            if(v is int||v is long){b.Append(Convert.ToString(v,CultureInfo.InvariantCulture));return;}
            if(v is float||v is double||v is decimal){double number=Convert.ToDouble(v,CultureInfo.InvariantCulture);if(double.IsNaN(number)||double.IsInfinity(number))throw new FormatException("Invalid number.");b.Append(number.ToString("R",CultureInfo.InvariantCulture));return;}
            if(v is Dictionary<string,object> map){b.Append('{');bool first=true;foreach(var pair in map){if(!first)b.Append(',');first=false;Quoted(b,pair.Key);b.Append(':');Write(b,pair.Value,depth+1);}b.Append('}');return;}
            if(v is List<object> list){b.Append('[');bool first=true;foreach(var item in list){if(!first)b.Append(',');first=false;Write(b,item,depth+1);}b.Append(']');return;}
            throw new FormatException("Unsupported JSON value.");
        }
        private sealed class Reader
        {
            readonly string text;int pos;
            public Reader(string input){text=input??"";if(text.Length>4_000_000)throw new FormatException("JSON too large.");}
            void Space(){while(pos<text.Length&&char.IsWhiteSpace(text[pos]))pos++;}
            bool Take(char c){Space();if(pos<text.Length&&text[pos]==c){pos++;return true;}return false;}
            void Need(char c){if(!Take(c))throw new FormatException("Malformed JSON.");}
            public object Read(){var value=Value(0);Space();if(pos!=text.Length)throw new FormatException("Trailing JSON.");return value;}
            object Value(int depth){
                if(depth>64)throw new FormatException("JSON nesting too deep.");Space();if(pos>=text.Length)throw new FormatException("Unexpected end of JSON.");
                char c=text[pos];if(c=='"')return String();if(c=='{'){pos++;var map=new Dictionary<string,object>(StringComparer.Ordinal);if(Take('}'))return map;do{Space();string key=String();Need(':');map[key]=Value(depth+1);}while(Take(','));Need('}');return map;}
                if(c=='['){pos++;var list=new List<object>();if(Take(']'))return list;do{list.Add(Value(depth+1));}while(Take(','));Need(']');return list;}
                if(c=='t'){Literal("true");return true;}if(c=='f'){Literal("false");return false;}if(c=='n'){Literal("null");return null;}
                int start=pos;while(pos<text.Length&&"-+0123456789.eE".IndexOf(text[pos])>=0)pos++;string n=text.Substring(start,pos-start);
                if(long.TryParse(n,NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out long integer))return integer;
                if(double.TryParse(n,NumberStyles.Float,CultureInfo.InvariantCulture,out double number)&&!double.IsNaN(number)&&!double.IsInfinity(number))return number;
                throw new FormatException("Invalid JSON number.");
            }
            void Literal(string value){if(pos+value.Length>text.Length||string.CompareOrdinal(text,pos,value,0,value.Length)!=0)throw new FormatException("Invalid JSON literal.");pos+=value.Length;}
            string String(){
                if(pos>=text.Length||text[pos++]!='"')throw new FormatException("Expected JSON string.");var b=new StringBuilder();while(pos<text.Length){char c=text[pos++];if(c=='"')return b.ToString();if(c<32)throw new FormatException("Invalid string character.");if(c!='\\'){b.Append(c);continue;}if(pos>=text.Length)throw new FormatException("Invalid escape.");c=text[pos++];switch(c){case '"':case '\\':case '/':b.Append(c);break;case 'b':b.Append('\b');break;case 'f':b.Append('\f');break;case 'n':b.Append('\n');break;case 'r':b.Append('\r');break;case 't':b.Append('\t');break;case 'u':if(pos+4>text.Length||!ushort.TryParse(text.Substring(pos,4),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out ushort code))throw new FormatException("Invalid Unicode escape.");b.Append((char)code);pos+=4;break;default:throw new FormatException("Invalid escape.");}}throw new FormatException("Unclosed JSON string.");
            }
        }
    }
}
