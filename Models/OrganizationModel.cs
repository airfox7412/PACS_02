using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Runtime.Serialization;

namespace Api.Models
{
    /// <summary>
    /// 醫療機構(醫院、衛生所)
    /// </summary>
    public partial class OrganizationModel {
        /// <summary>
        /// ID
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 醫療機構代碼
        /// </summary>
        public string OrgCode { get; set; }

        /// <summary>
        /// 醫院等級
        /// </summary>
        public string MedLevel { get; set; }
        /// <summary>
        /// 醫院等級名稱
        /// </summary>
        public string MedLevelName { get; set; }

        /// <summary>
        /// 醫院角色
        /// </summary>
        public string Role { get; set; }

        /// <summary>
        /// 醫療機構中文簡稱
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 別名
        /// </summary>
        public string Alias { get; set; }

        /// <summary>
        /// 電話
        /// </summary>
        public string Phone { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string Address { get; set; }

        /// <summary>
        /// 傳真
        /// </summary>
        public string Fax { get; set; }

        /// <summary>
        /// 電子郵件
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// 上層醫院ID
        /// </summary>
        public string PartOfOrganizationId { get; set; }

        /// <summary>
        /// 建立時間
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// 建立醫事人員ID
        /// </summary>
        public string CreatePractitionerId { get; set; }

        /// <summary>
        /// 最後修改時間
        /// </summary>
        public DateTime? UpdateTime { get; set; }

        /// <summary>
        /// 最後修改醫事人員ID
        /// </summary>
        public string UpdatePractitionerId { get; set; }

        /// <summary>
        /// 管轄醫院ID
        /// </summary>
        public string ManageOfOrganizationId { get; set; }
        /// <summary>
        /// 管轄醫院名稱
        /// </summary>
        public string ManageOfOrganizationName { get; set; }

        /// <summary>
        /// 負責之航空公司
        /// </summary>
        public string AirOrganizationId { get; set; }
        /// <summary>
        /// 航空公司名稱
        /// </summary>
        public string AirOrganizationName { get; set; }

        /// <summary>
        /// 啟用狀態
        /// </summary>
        [Required()]
        public bool IsActive { get; set; }

        /// <summary>
        /// 是否已上線
        /// </summary>
        public bool? IsOnline { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string Area { get; set; }

        /// <summary>
        /// 責任醫院
        /// </summary>
        public virtual List<ResponsibilityOrganizationModel> ResponsibilityOrganizations { get; set; }

        /// <summary>
        /// 需求醫院
        /// </summary>
        public virtual List<RequireOrganizationModel> RequireOrganizations { get; set; }
    }

    /// <summary>
    /// 醫療機構(醫院、衛生所)
    /// </summary>
    public class OrganizationUpdateModel
    {
        /// <summary>
        /// ID
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 醫療機構代碼
        /// </summary>
        public string OrgCode { get; set; }

        /// <summary>
        /// 醫院等級
        /// </summary>
        public string MedLevel { get; set; }
        /// <summary>
        /// 醫院等級名稱
        /// </summary>
        public string MedLevelName { get; set; }

        /// <summary>
        /// 醫院角色
        /// </summary>
        public string Role { get; set; }

        /// <summary>
        /// 醫療機構中文簡稱
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 別名
        /// </summary>
        public string Alias { get; set; }

        /// <summary>
        /// 電話
        /// </summary>
        public string Phone { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        public string Address { get; set; }

        /// <summary>
        /// 傳真
        /// </summary>
        public string Fax { get; set; }

        /// <summary>
        /// 電子郵件
        /// </summary>
        public string Email { get; set; }

        /// <summary>
        /// 上層醫院ID
        /// </summary>
        public string PartOfOrganizationId { get; set; }

        /// <summary>
        /// 建立時間
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// 建立醫事人員ID
        /// </summary>
        public string CreatePractitionerId { get; set; }

        /// <summary>
        /// 最後修改時間
        /// </summary>
        public DateTime? UpdateTime { get; set; }

        /// <summary>
        /// 最後修改醫事人員ID
        /// </summary>
        public string UpdatePractitionerId { get; set; }

        /// <summary>
        /// 管轄醫院ID
        /// </summary>
        public string ManageOfOrganizationId { get; set; }
        /// <summary>
        /// 管轄醫院名稱
        /// </summary>
        public string ManageOfOrganizationName { get; set; }

        /// <summary>
        /// 負責之航空公司
        /// </summary>
        public string AirOrganizationId { get; set; }
        /// <summary>
        /// 航空公司名稱
        /// </summary>
        public string AirOrganizationName { get; set; }

        /// <summary>
        /// 啟用狀態
        /// </summary>
        [Required()]
        public bool IsActive { get; set; }

        /// <summary>
        /// 是否已上線
        /// </summary>
        public bool? IsOnline { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public string Area { get; set; }
    }
    public class ResponsibilityOrganizationModel
    {
        /// <summary>
        /// 責任醫院ID
        /// </summary>
        public string ResponsibilityOrganizationId { get; set; }
        /// <summary>
        /// 責任醫院名稱
        /// </summary>
        public string ResponsibilityOrganizationName { get; set; }
        /// <summary>
        /// 區域名稱
        /// </summary>
        public string AreaName { get; set; }
    }

    public class RequireOrganizationModel
    {
        /// <summary>
        /// 需求醫院ID
        /// </summary>
        public string RequireOrganizationId { get; set; }
        /// <summary>
        /// 責任醫院ID
        /// </summary>
        public string ResponsibilityOrganizationId { get; set; }
        /// <summary>
        /// 需求醫院名稱
        /// </summary>
        public string RequireOrganizationName { get; set; }
        /// <summary>
        /// 區域名稱
        /// </summary>
        public string AreaName { get; set; }
    }

    public class ManageOrganizationModel
    {
        /// <summary>
        /// 管理機構ID
        /// </summary>
        public string ManageOrganizationId { get; set; }
        /// <summary>
        /// 基層機構ID
        /// </summary>
        public string RequestOrganizationId { get; set; }
    }
}
