using Database.Core;
using Database.Core.Interfaces;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Api.Library;
using Api.Entities;
using Api.Models;
using Api.Repositories;
using Mapster;
using MySql.Data.MySqlClient;
using Dapper;

namespace Api.Controllers;

/// <summary>
/// 圖片檔
/// </summary>
[Authorize]
public class DicomPictureController : ControllerBase<DicomPictureRepository, DicomPicture, DicomPictureModel>
{
    /// <summary>
    /// ToModel
    /// </summary>
    /// <param name="entity"></param>
    /// <returns></returns>
    protected override DicomPictureModel ToModel(DicomPicture entity)
    {
        var model = entity.Adapt<DicomPictureModel>();
        return model;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
#if DEBUG
    [AllowAnonymous]
#endif
    [HttpGet("/DicomPicture/DelMoreRec")]
    public IActionResult DelMoreRec()
    {
        // ReSharper disable once StringLiteralTypo
        var configurationBuilder = new ConfigurationBuilder().AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
        var configuration = configurationBuilder.Build();
        var connString = configuration.GetConnectionString("Db");
        
        using (var conn = new MySqlConnection(connString))
        {
            var sqlStr = "SELECT * FROM dicom_picture ";
            sqlStr += "GROUP BY image ";
            sqlStr += "HAVING COUNT(image) > 1 ";
            sqlStr += "LIMIT 5000";
            var dps = conn.Query<DicomPicture>(sqlStr).ToList();
            foreach(var i in dps)
            {
                System.Diagnostics.Debug.WriteLine(i);
            }
        }

        return Ok();
    }

    /// <summary>
    /// 新增DICOM Files
    /// </summary>
    /// <param name="body"></param>
    /// <returns></returns>
#if DEBUG
    [AllowAnonymous]
#endif
    [HttpPost("/DicomPicture/PostDicom")]
    public async Task<IActionResult> PostDicom([FromForm] DicomFileModel body)
    {
        try
        {
            foreach (var file in body.Files)
            {
                var filePath = Path.Combine(SystemConfig.UploadFiles, "Dicoms");
                if (!Directory.Exists(filePath))
                    Directory.CreateDirectory(filePath);
                var dcmFile = Path.GetFileName(file.FileName);
                var filename = Path.Combine(filePath, dcmFile);
                using var stream = new FileStream(filename, FileMode.Create);
                await file.CopyToAsync(stream);
            }
            return Ok("儲存成功");
        }
        catch (Exception ex)
        {
            Logger.Error($"PostDicom->{ex.Message}");
            return BadRequest("儲存失敗");
        }
    }

    /// <summary>
    /// Rename
    /// </summary>
    /// <returns></returns>
    [HttpGet("/DicomPicture/Rename")]
    public IActionResult Rename()
    {
        var bakPath = Path.Combine(SystemConfig.PacsFiles, "backup");
        DirectoryInfo root = new DirectoryInfo(bakPath);
        foreach (FileInfo f in root.GetFiles()) //遍歷文件夾下的每個文件
        {
            Logger.Info(f.Name);
            var dcmName = f.Name;
            var dcmFile = dcmName.Substring(0, 16) + "dcm";
            System.IO.File.Move($"{bakPath}\\{f.Name}", $"{bakPath}\\{dcmFile}");
            Logger.Info("改名:" + dcmFile);
        }
        return Ok();
    }

    /// <summary>
    /// 建構式
    /// </summary>
    /// <param name="auditEventService"></param>
    /// <param name="accessor"></param>
    public DicomPictureController(IAuditEventService auditEventService, IHttpContextAccessor accessor) : base(auditEventService, accessor)
    {
    }
}