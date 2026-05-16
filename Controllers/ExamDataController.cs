using Api.Entities;
using Api.Models;
using Api.Repositories;
using Database.Core;
using Database.Core.Interfaces;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OData.Edm;
using Syncfusion.XlsIO;
using System;
using System.IO;
using System.Linq;

namespace Api.Controllers;

/// <summary>
/// 報告資料
/// </summary>
[Authorize]
public class ExamDataController : ControllerBase<ExamDataRepository, ExamData, ExamDataModel>
{
    //private static Logger _logger = LogManager.GetCurrentClassLogger();
    private static readonly string BasePath = AppContext.BaseDirectory;

    /// <summary>
    /// ToModel
    /// </summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    protected override ExamDataModel ToModel(ExamData entity)
    {
        //var accRep = new AccountRepository(Repository);
        var model = entity.Adapt<ExamDataModel>();

        return model;
    }

    /// <summary>
    /// UpdateExamData
    /// </summary>
    /// <returns></returns>
    [HttpGet("/ExamData/UpdateExamData")]
    public IActionResult UpdateExamData()
    {
        var sdate = DateTime.Parse("2025-05-13");
        var edate = DateTime.Parse("2025-06-05");
        var eds = Repository.DataSet
            .Where(c => c.ExamDateTime >= sdate.Date && c.ExamDateTime <= edate.Date)
            .ToList();
        foreach (var item in eds)
        {
            if(!item.Memo1.Contains("@")) continue;
            var arr = item.Memo1.Split('@');
            item.Recommand = arr[1];
            Repository.Update(item);
        }
        return Ok();
    }

    /// <summary>
    /// 影像報告匯出報表
    /// </summary>
    /// <param name="sdate">開始日期</param>
    /// <param name="edate">結束日期</param>
    /// <returns></returns>
    [HttpGet("/ExamData/ExportReport")]
    [AllowAnonymous]
    public IActionResult ExportReport(string sdate, string edate)
    {
        var edRep = new ExamDataRepository(Repository);
        var pmRep = new PatientMainRepository(Repository);
        var pdRep = new PatientDetailRepository(Repository);
        var toDay = DateTime.Now;
        var startDate = toDay;
        var endDate = toDay.AddDays(-14);
        if (!string.IsNullOrEmpty(sdate))
            startDate = Date.Parse(sdate);
        if (!string.IsNullOrEmpty(edate))
            endDate = Date.Parse(edate);
        var pdDatas = pdRep.DataSet.ToList();
        var models = pdDatas.Where(c => c.StudyDate >= startDate && c.StudyDate <= endDate).ToList();

        var xlsFile = Path.Combine(BasePath, "Reports", "影像報告.xlsx");
        //Instantiate the spreadsheet creation engine.
        var excelEngine = new ExcelEngine();
        //Loads or open an existing workbook through Open method of IWorkbooks
        var inputStream = new FileStream(xlsFile, FileMode.Open);
        var workbook = excelEngine.Excel.Workbooks.Open(inputStream);
        var worksheet = workbook.Worksheets[0];
        inputStream.Close();

        worksheet.Name = $"{sdate}~{edate}-影像報告";
        const int columnCount = 9;
        worksheet.Range[1, 1].Value = "影像報告";
        worksheet.Range[1, 1, 1, columnCount].Merge();
        worksheet.Range[1, 1, 1, columnCount].Borders.LineStyle = ExcelLineStyle.Thin;
        worksheet.Range[1, 1, 1, columnCount].Borders[ExcelBordersIndex.DiagonalUp].LineStyle = ExcelLineStyle.None;
        worksheet.Range[1, 1, 1, columnCount].Borders[ExcelBordersIndex.DiagonalDown].LineStyle = ExcelLineStyle.None;
        worksheet.Range[1, 1, 1, columnCount].HorizontalAlignment = ExcelHAlign.HAlignCenter;

        const int instCol = 9;
        worksheet.Range[2, 1].Value = "身分證號";
        worksheet.Range[2, 2].Value = "看診日期";
        worksheet.Range[2, 3].Value = "姓名";
        worksheet.Range[2, 4].Value = "性別";
        worksheet.Range[2, 5].Value = "部位";
        worksheet.Range[2, 6].Value = "檢查單號";
        worksheet.Range[2, 7].Value = "片";
        worksheet.Range[2, 8].Value = "檢查";
        worksheet.Range[2, 9].Value = "報告";

        var row = 3;
        foreach (var model in models)
        {
            var pat = pmRep.DataSet.FirstOrDefault(c => c.PatientId == model.PatientId);
            var imgReport = edRep.DataSet
                .FirstOrDefault(c => c.StudyId == model.AccessionNumber)?.Memo1;
            worksheet.Range[row, 1].Text = model.PatientId;
            worksheet.Range[row, 2].Text = model.StudyDate?.ToString("yyyy-MM-dd");
            worksheet.Range[row, 3].Text = pat?.PatientName;
            worksheet.Range[row, 4].Text = pat?.PatientSex;
            worksheet.Range[row, 5].Text = model.BodyPartExamined;
            worksheet.Range[row, 6].Text = model.AccessionNumber;
            worksheet.Range[row, 7].Text = model.InstanceNumber.ToString();
            worksheet.Range[row, 8].Text = model.Modality;
            worksheet.Range[row, 9].Text = imgReport;
            row++;
        }

        worksheet.UsedRange.AutofitColumns();
        worksheet.Range[1, 1, row, instCol].Borders.LineStyle = ExcelLineStyle.Thin;
        worksheet.Range[1, 1, row, instCol].Borders[ExcelBordersIndex.DiagonalUp].LineStyle = ExcelLineStyle.None;
        worksheet.Range[1, 1, row, instCol].Borders[ExcelBordersIndex.DiagonalDown].LineStyle = ExcelLineStyle.None;
        worksheet.Range[1, 1, row, instCol].HorizontalAlignment = ExcelHAlign.HAlignLeft;

        try
        {
            //輸出
            workbook.Version = ExcelVersion.Excel2016;
            var outputStream = new MemoryStream();
            workbook.SaveAs(outputStream);
            workbook.Close();
            excelEngine.Dispose();
            outputStream.Position = 0;
            return new FileStreamResult(outputStream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
                { FileDownloadName = $"影像報告_{DateTime.Now.Ticks}.xlsx" };
        }
        catch (Exception ex)
        {
            Logger.Error(ex.InnerException);
            return new BadRequestResult();
        }
    }

    /// <summary>
    /// 建構式
    /// </summary>
    /// <param name="auditEventService"></param>
    /// <param name="accessor"></param>
    public ExamDataController(IAuditEventService auditEventService, IHttpContextAccessor accessor) : base(auditEventService, accessor)
    {
    }
}