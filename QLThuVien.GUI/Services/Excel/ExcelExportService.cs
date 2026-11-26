using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;

namespace QLThuVien.GUI.Services.Excel
{
    public static class ExcelExportService
    {
        public static void Export(DataTable table,string path,string reportTitle)
        {
            Export(table,path,reportTitle,null,null);
        }

        public static void Export(DataTable table,string path,string reportTitle,IEnumerable<string> filters,IEnumerable<string> summary)
        {
            if(table==null)throw new ArgumentNullException("table");
            if(File.Exists(path))File.Delete(path);
            using(var zip=ZipFile.Open(path,ZipArchiveMode.Create))
            {
                Add(zip,"[Content_Types].xml",ContentTypes());
                Add(zip,"_rels/.rels",RootRels());
                Add(zip,"xl/workbook.xml",Workbook());
                Add(zip,"xl/_rels/workbook.xml.rels",WorkbookRels());
                Add(zip,"xl/styles.xml",Styles());
                Add(zip,"xl/worksheets/sheet1.xml",Sheet(table,reportTitle,filters,summary));
            }
        }

        private static void Add(ZipArchive z,string name,string text)
        {var e=z.CreateEntry(name,CompressionLevel.Optimal);using(var sw=new StreamWriter(e.Open(),new UTF8Encoding(false)))sw.Write(text);}
        private static string X(string s){return SecurityElement.Escape(s??"")??"";}
        private static string Col(int i){string s="";i++;while(i>0){i--;s=(char)('A'+i%26)+s;i/=26;}return s;}
        private static string Cell(string r,object v,int style)
        {
            if(v==null||v==DBNull.Value)return "<c r=\""+r+"\" s=\""+style+"\" t=\"inlineStr\"><is><t></t></is></c>";
            if(v is DateTime)return "<c r=\""+r+"\" s=\"3\" t=\"inlineStr\"><is><t>"+X(((DateTime)v).ToString("dd/MM/yyyy HH:mm"))+"</t></is></c>";
            if(v is byte||v is short||v is int||v is long||v is decimal||v is double||v is float)return "<c r=\""+r+"\" s=\""+style+"\"><v>"+Convert.ToString(v,CultureInfo.InvariantCulture)+"</v></c>";
            return "<c r=\""+r+"\" s=\""+style+"\" t=\"inlineStr\"><is><t xml:space=\"preserve\">"+X(Convert.ToString(v))+"</t></is></c>";
        }

        private static string Sheet(DataTable t,string title,IEnumerable<string> filters,IEnumerable<string> summary)
        {
            string filterText=string.Join(" | ",filters??Enumerable.Empty<string>());
            string summaryText=string.Join(" | ",summary??Enumerable.Empty<string>());
            string last=Col(Math.Max(0,t.Columns.Count-1));
            var b=new StringBuilder();
            b.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetViews><sheetView workbookViewId=\"0\"><pane ySplit=\"7\" topLeftCell=\"A8\" activePane=\"bottomLeft\" state=\"frozen\"/></sheetView></sheetViews><sheetFormatPr defaultRowHeight=\"18\"/><cols>");
            for(int c=0;c<t.Columns.Count;c++)b.Append("<col min=\"").Append(c+1).Append("\" max=\"").Append(c+1).Append("\" width=\"19\" customWidth=\"1\"/>");
            b.Append("</cols><sheetData>");
            b.Append("<row r=\"1\" ht=\"25\" customHeight=\"1\"><c r=\"A1\" s=\"1\" t=\"inlineStr\"><is><t>").Append(X("HỆ THỐNG QUẢN LÝ THƯ VIỆN ĐẠI HỌC QUỐC GIA")).Append("</t></is></c></row>");
            b.Append("<row r=\"2\" ht=\"25\" customHeight=\"1\"><c r=\"A2\" s=\"1\" t=\"inlineStr\"><is><t>").Append(X((title??"Báo cáo").ToUpperInvariant())).Append("</t></is></c></row>");
            b.Append("<row r=\"3\"><c r=\"A3\" s=\"4\" t=\"inlineStr\"><is><t>Thời gian xuất: ").Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm")).Append("</t></is></c></row>");
            b.Append("<row r=\"4\"><c r=\"A4\" s=\"4\" t=\"inlineStr\"><is><t xml:space=\"preserve\">Bộ lọc: ").Append(X(filterText)).Append("</t></is></c></row>");
            b.Append("<row r=\"5\"><c r=\"A5\" s=\"4\" t=\"inlineStr\"><is><t xml:space=\"preserve\">Tổng quan: ").Append(X(summaryText)).Append("</t></is></c></row>");
            b.Append("<row r=\"7\">");
            for(int c=0;c<t.Columns.Count;c++)b.Append(Cell(Col(c)+"7",t.Columns[c].ColumnName,2));
            b.Append("</row>");
            int rr=8;
            foreach(DataRow row in t.Rows){b.Append("<row r=\"").Append(rr).Append("\">");for(int c=0;c<t.Columns.Count;c++)b.Append(Cell(Col(c)+rr,row[c],0));b.Append("</row>");rr++;}
            b.Append("</sheetData><autoFilter ref=\"A7:").Append(last).Append(Math.Max(7,rr-1)).Append("\"/><mergeCells count=\"4\"><mergeCell ref=\"A1:").Append(last).Append("1\"/><mergeCell ref=\"A2:").Append(last).Append("2\"/><mergeCell ref=\"A4:").Append(last).Append("4\"/><mergeCell ref=\"A5:").Append(last).Append("5\"/></mergeCells></worksheet>");
            return b.ToString();
        }
        private static string ContentTypes(){return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>";}
        private static string RootRels(){return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>";}
        private static string Workbook(){return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Báo cáo\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>";}
        private static string WorkbookRels(){return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>";}
        private static string Styles(){return "<?xml version=\"1.0\" encoding=\"UTF-8\"?><styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><fonts count=\"3\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"15\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts><fills count=\"3\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFD9EAF7\"/><bgColor indexed=\"64\"/></patternFill></fill></fills><borders count=\"2\"><border/><border><left style=\"thin\"/><right style=\"thin\"/><top style=\"thin\"/><bottom style=\"thin\"/></border></borders><cellXfs count=\"5\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\"/><xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\"/><xf numFmtId=\"0\" fontId=\"2\" fillId=\"2\" borderId=\"1\"/><xf numFmtId=\"14\" fontId=\"0\" fillId=\"0\" borderId=\"1\"/><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellXfs></styleSheet>";}
    }
}
