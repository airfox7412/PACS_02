using Database.Core;
using Database.Core.Models;
using Database.Core.Interfaces;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Api.Entities;
using Api.Models;
using Api.Repositories;
using Api.Library;

namespace Api.Controllers;

/// <summary>
/// 公用資料
/// </summary>
[Authorize]
public class SystemcodeController : ControllerBase<SystemcodeRepository, Systemcode, SystemcodeModel>
{
    /// <summary>
    /// 0性別
    /// </summary>
    /// <returns></returns>
    [DisplayName("0性別")]
    [HttpGet("/Systemcode/Gender")]
    public IEnumerable<SelectNoModel>Gender() => Repository.GetTexts(0);

    /// <summary>
    /// 應用程式集區applicationPools
    /// </summary>
    /// <returns></returns>
    [HttpGet("/Systemcode/PoolReset")]
    public IActionResult PoolReset()
    {
        if (!CommonHelper.CheckSuper(User.Identity!.Name))
            return Unauthorized();

        const string appcmd = @"%systemroot%\system32\inetsrv\appcmd.exe";
        var result = ExecuteCommand($"{appcmd} list APPPOOL");
        if (!string.IsNullOrEmpty(result.Error)) return BadRequest();

        var arrayOutput = result.Output.Split('\n');
        foreach (var s in arrayOutput)
        {
            if (string.IsNullOrEmpty(s)) continue;
            // ReSharper disable once IdentifierTypo
            var apoolName = ParserPool(s);
            // ReSharper disable once StringLiteralTypo
            result = ExecuteCommand($"{appcmd} stop APPPOOL \"{apoolName}\"");
            Logger.Debug(result.Output);
            // ReSharper disable once StringLiteralTypo
            result = ExecuteCommand($"{appcmd} start APPPOOL \"{apoolName}\"");
            Logger.Debug(result.Output);
        }
        return Ok();
    }

    private static string ParserPool(string s)
    {
        var sInt = 0;
        var eInt = 0;
        for (var x = 0; x < s.Length - 1; x++)
        {
            var w = s.Substring(x, 1);
            if (w == "\"" && sInt == 0)
                sInt = x + 1;
            else if (w == "\"")
            {
                eInt = x - 1;
                break;
            }
        }

        return s.Substring(sInt, eInt - sInt + 1);
    }
    private static OutputModel ExecuteCommand(string command)
    {
        var process = new System.Diagnostics.Process();
        process.StartInfo.FileName = "cmd.exe";
        process.StartInfo.Arguments = "/c " + command;
        process.StartInfo.RedirectStandardOutput = true;
        process.StartInfo.RedirectStandardError = true;
        process.StartInfo.CreateNoWindow = true;
        process.StartInfo.UseShellExecute = false;
        process.StartInfo.Verb = "runas";
        process.Start();
        process.WaitForExit();

        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        var model = new OutputModel
        {
            Output = output,
            Error = error
        };
        return model;
    }
    private class OutputModel
    {
        public string Output { get; set; }
        public string Error { get; set; }
    }

    /// <summary>
    /// 稽核
    /// </summary>
    /// <param name="auditEventService"></param>
    /// <param name="accessor"></param>
    public SystemcodeController(IAuditEventService auditEventService, IHttpContextAccessor accessor) : base(auditEventService, accessor)
    {
    }
}