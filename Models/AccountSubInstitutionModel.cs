using System;
using System.ComponentModel.DataAnnotations;
using Newtonsoft.Json;

namespace Api.Models
{
    /// <summary>
    /// 醫師兼任醫院
    /// </summary>
    public class AccountSubInstitutionModel : AccountSubInstitutionModifyModel
    {
        /// <summary>
        /// 機構名稱
        /// </summary>
        public string OrgName { get; set; }
    }

    /// <summary>
    /// 醫師兼任醫院
    /// </summary>
    public class AccountSubInstitutionModifyModel
    {
        /// <summary>
        /// 使用者帳號代碼
        /// </summary>
        [Key]
        [Required()]
        public string AccountNo { get; set; }

        /// <summary>
        /// 機構代碼
        /// </summary>
        [Required()]
        public string OrgCode { get; set; }
        /// <summary>
        /// 單位角色
        /// </summary>
        [Required()]
        public string RoleNo { get; set; }
        /// <summary>
        /// 啟用狀態
        /// </summary>
        [Required()]
        public bool? IsActive { get; set; }
    }
}
