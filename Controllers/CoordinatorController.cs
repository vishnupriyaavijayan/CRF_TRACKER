using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using CRF_TRACKER.App_Code;
using CRF_TRACKER.Attributes;
using CRF_TRACKER.Models;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using ClosedXML.Excel;
using System.IO;

namespace CRF_TRACKER.Controllers
{

    [RoleAuthorize("Coordinator")]
    [CaptureAction]
    public class CoordinatorController : Controller
    {
        // GET: Coordinator

        static DataSet ds = null;
        OracleCommand com = new OracleCommand();

        public string conStr1;
        public string constr;
        OracleDataReader dr;
        public ActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public ActionResult coord_Dashboard()
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            //int todoCount = 0;
            int crfCount = 0;
            int pendingCount = 0;
            int recommendedCount = 0;
            int returnCount = 0;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                //using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM Maaf_int_crf_ctomst", con))
                //{
                //    todoCount = Convert.ToInt32(cmd.ExecuteScalar());
                //}

                using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL", con))
                {
                    crfCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL WHERE STATUS = 2", con))
                {
                    pendingCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                using (OracleCommand cmd = new OracleCommand(@"
                                    SELECT COUNT(DISTINCT m.module_id)
                                    FROM MAAF_INT_CRF_MASTERTBL m
                                    WHERE m.Status >= 3
                                      AND m.Status NOT IN (8,9,10,11,12,13,14)
                                ", con))
                {
                    recommendedCount = Convert.ToInt32(cmd.ExecuteScalar());
                }

                using (OracleCommand cmd = new OracleCommand("SELECT COUNT(*) FROM MAAF_INT_CRF_MASTERTBL WHERE STATUS = 9", con))
                {
                    returnCount = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }

            //ViewBag.ToDoCount = todoCount;
            ViewBag.CRFCount = crfCount;
            ViewBag.Coord_PendingCount = pendingCount;
            ViewBag.Coord_RecommendedCount = recommendedCount;
            ViewBag.Coord_ReturnedCount = returnCount;

            return View();
        }

        [HttpGet]
        public ActionResult CoordCRF(int? status = null)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            List<BRSViewModel> brsList = new List<BRSViewModel>();
            string query = "";
            string viewName = "CoordCRF"; // Default view

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    if (status == 2)
                    {
                        query = @"
                    SELECT 
                        m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                        m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                        f.FilePath, f.file_type, f.UploadedDate, f.file_data
                    FROM MAAF_INT_CRF_MASTERTBL m


                    LEFT JOIN Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id
                    WHERE m.Status = 2
                    ORDER BY m.SubmittedDate DESC";
                        viewName = "PendingView";
                    }
                    else if (status == 3)
                    {
                        query = @"
                    SELECT *
                                    FROM (
                                        SELECT 
                                            m.module_id,
                                            m.ModuleType,
                                            m.ModuleName,
                                            m.department_id,
                                            m.RequirementDesc,
                                            m.Priority,
                                            m.ExpectedDate,
                                            m.SubmittedBy,
                                            m.SubmittedDate,
                                            m.Status,
                                            m.module_title,
                                            f.FilePath,
                                            f.file_type,
                                            f.UploadedDate,
                                            f.file_data,
                                            ROW_NUMBER() OVER (
                                                PARTITION BY m.module_id
                                                ORDER BY f.UploadedDate DESC
                                            ) rn
                                        FROM MAAF_INT_CRF_MASTERTBL m
                                        LEFT JOIN Maaf_int_CRF_Module_Files f
                                               ON m.module_id = f.module_id
                                        WHERE m.Status >= 3
                                          AND m.Status NOT IN (8,9,10,11,12,13,14)
                                    )
                                    WHERE rn = 1
                                    ORDER BY SubmittedDate DESC";
                        viewName = "RecommendedView";
                    }
                    else if (status == 9)
                    {
                        query = @"
                    SELECT 
                        m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                        m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                        f.FilePath, f.file_type, f.UploadedDate, f.file_data
                    FROM MAAF_INT_CRF_MASTERTBL m
                    LEFT JOIN Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id
                    WHERE m.Status = 9
                    ORDER BY m.SubmittedDate DESC";
                        viewName = "ReturnedCRFView";
                    }
                    else
                    {
                        // All statuses 2, 3, 9 for CoordCRF
                        query = @"
                   SELECT 
                                m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                                m.Priority, m.ExpectedDate, m.SubmittedBy, m.SubmittedDate, m.Status, m.module_title,
                                f.FilePath, f.file_type, f.UploadedDate, f.file_data
                            FROM MAAF_INT_CRF_MASTERTBL m
                            LEFT JOIN Maaf_int_CRF_Module_Files f 
                                   ON m.module_id = f.module_id
                            WHERE m.Status >= 1
                            ORDER BY m.SubmittedDate DESC";
                        viewName = "CoordCRF";
                    }

                    cmd.CommandText = query;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            try
                            {
                                brsList.Add(new BRSViewModel
                                {
                                    Module_Id = Convert.ToInt32(reader["module_id"]),
                                    ModuleType = Convert.ToString(reader["ModuleType"]),
                                    ModuleName = Convert.ToString(reader["ModuleName"]),
                                    DepartmentId = Convert.ToInt32(reader["department_id"]),
                                    RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                    Priority = Convert.ToString(reader["Priority"]),
                                    ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                    SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                    SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                    Module_Title = Convert.ToString(reader["module_title"]),
                                    Status = Convert.ToInt32(reader["Status"]),
                                    FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                    FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                    FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"]),
                                    FileData = reader["file_data"] == DBNull.Value ? null : (byte[])reader["file_data"]
                                });
                            }
                            catch (Exception ex)
                            {
                                throw new Exception($"Row failed. Details: {ex.Message}", ex);
                            }
                        }
                    }
                }
            }

            return View(viewName, brsList);
        }

        [HttpGet]
        public ActionResult CRF_CoordTitle()
        {
            List<SelectBrsTitle> moduleList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                int userId = Convert.ToInt32(Session["user_id"]);

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = "SELECT DISTINCT m.module_id,m.module_title FROM MAAF_INT_CRF_MASTERTBL m WHERE m.status = 2";
                    OracleCommand cmd = new OracleCommand(query, con);

                    cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string crfId = reader["module_id"].ToString();
                            string CRFTitle = reader["module_title"].ToString();
                            moduleList.Add(new SelectBrsTitle
                            {
                                Value = crfId,     // Now using module_id
                                Text = CRFTitle
                            });
                        }
                    }

                    con.Close();
                }

                return View(moduleList);
            }
            catch (Exception ex)
            {
                return View(new List<SelectBrsTitle>());
            }
        }

        [HttpGet]
        public ActionResult GetCRFDetails(string CRFid) // moduleId is brs_title here
        {
            List<BRSViewModel> brsList = new List<BRSViewModel>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                SELECT 
                    m.module_id, m.ModuleType, m.ModuleName, m.department_id, m.RequirementDesc,
                    m.Priority, m.ExpectedDate, m.SubmittedBy,subm.EMP_NAME AS SubmittedBy_Name, m.SubmittedDate, m.Status, m.module_title,
                    f.FilePath, f.file_type, f.UploadedDate, f.file_data, 
                    r.bh_id, r.bh_remarks, r.bh_recom_date,
                    bh.EMP_NAME AS BH_NAME
                FROM MAAF_INT_CRF_MASTERTBL m
                LEFT JOIN Maaf_int_CRF_Module_Files f ON m.module_id = f.module_id
                LEFT JOIN MAAF_INT_CRF_RECOMMEND r ON m.module_id = r.module_id
                LEFT JOIN logininternal bh ON r.bh_id = bh.EMP_CODE
                LEFT JOIN logininternal subm ON m.SubmittedBy = subm.EMP_CODE
                WHERE m.module_id = :CRFid
                ORDER BY m.SubmittedDate DESC";

                        cmd.Parameters.Add(new OracleParameter("CRFId", CRFid));

                        using (var reader = cmd.ExecuteReader())
                        {
                            Dictionary<int, BRSViewModel> crfMap = new Dictionary<int, BRSViewModel>();
                            while (reader.Read())
                            {
                                int crfId = Convert.ToInt32(reader["module_id"]);

                                if (!crfMap.ContainsKey(crfId))
                                {
                                    crfMap[crfId] = new BRSViewModel
                                    {
                                        Module_Id = crfId,
                                        ModuleType = Convert.ToString(reader["ModuleType"]),
                                        ModuleName = Convert.ToString(reader["ModuleName"]),
                                        DepartmentId = Convert.ToInt32(reader["department_id"]),
                                        RequirementDesc = Convert.ToString(reader["RequirementDesc"]),
                                        Priority = Convert.ToString(reader["Priority"]),
                                        ExpectedDate = Convert.ToDateTime(reader["ExpectedDate"]),
                                        SubmittedBy = Convert.ToInt32(reader["SubmittedBy"]),
                                        SubmittedDate = Convert.ToDateTime(reader["SubmittedDate"]),
                                        Module_Title = Convert.ToString(reader["module_title"]),
                                        Status = Convert.ToInt32(reader["Status"]),
                                        FilePath = reader["FilePath"] == DBNull.Value ? null : Convert.ToString(reader["FilePath"]),
                                        FileType = reader["file_type"] == DBNull.Value ? null : Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"]),
                                        FileData = reader["file_data"] == DBNull.Value ? null : (byte[])reader["file_data"],

                                        // New fields from MAAF_INT_CRF_RECOMMEND
                                        BHId = reader["bh_id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["bh_id"]),
                                        BHRemarks = reader["bh_remarks"] == DBNull.Value ? null : Convert.ToString(reader["bh_remarks"]),
                                        BHRecomDate = reader["bh_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["bh_recom_date"]),
                                        BH_Name = reader["BH_NAME"] == DBNull.Value ? null : reader["BH_NAME"].ToString(),
                                        SubmittedBy_Name = reader["SubmittedBy_Name"] == DBNull.Value ? null : reader["SubmittedBy_Name"].ToString()
                                    };
                                }

                                // Add file entry if exists
                                if (reader["FilePath"] != DBNull.Value)
                                {
                                    crfMap[crfId].Files.Add(new BRSFile
                                    {
                                        FilePath = Convert.ToString(reader["FilePath"]),
                                        FileType = Convert.ToString(reader["file_type"]),
                                        FileUploadedDate = reader["UploadedDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UploadedDate"])
                                    });
                                }
                            }

                            brsList = crfMap.Values.ToList();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return PartialView("GetCRFDetails", brsList);
        }

        [HttpGet]
        [SkipRoleAuthorize]
        public ActionResult ViewCRFFile(int moduleId)
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"SELECT file_data, file_type 
                                FROM maaf_int_crf_module_files 
                                WHERE module_id = :moduleId";
                    cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            var fileBytes = reader["file_data"] as byte[];
                            var fileType = reader["file_type"].ToString();

                            return File(fileBytes, fileType); // 👈 returns blob as a file
                        }
                    }
                }
            }

            return HttpNotFound("File not found.");
        }



        [HttpPost]
        public ActionResult Coord_Recommendation(int CRFId, string CoordRemarks)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int CoordId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Insert into MAAF_INT_CRF_RECOMMEND with BH_RECOM_DATE = SYSDATE explicitly
                    using (var cmdInsert = con.CreateCommand())
                    {
                        cmdInsert.CommandText = @"
                    UPDATE MAAF_INT_CRF_RECOMMEND
                    SET coord_id = :coord_id,
                        coord_remarks = :coord_remarks,
                        coor_recom_date = SYSDATE
                    WHERE module_id = :module_id
                      AND coord_id IS NULL";

                        cmdInsert.Parameters.Add("coord_id", CoordId);
                        cmdInsert.Parameters.Add("coord_remarks", CoordRemarks);
                        cmdInsert.Parameters.Add("module_id", CRFId);

                        cmdInsert.ExecuteNonQuery();
                    }

                    // Update CRF status to 3
                    using (var cmdUpdate = con.CreateCommand())
                    {
                        cmdUpdate.CommandText = @"
                    UPDATE MAAF_INT_CRF_MASTERTBL 
                    SET Status = 3 
                    WHERE module_id = :module_id";

                        cmdUpdate.Parameters.Add("module_id", CRFId);
                        cmdUpdate.ExecuteNonQuery();
                    }
                }

                TempData["Success"] = "Recommendation saved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred: " + ex.Message;
            }

            return RedirectToAction("CRF_CoordTitle"); // or your main page
        }

        [HttpPost]
        public ActionResult Coord_Return(int CRFId, string CoordRemarks)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int CoordId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Insert into MAAF_INT_CRF_RECOMMEND with BH_RECOM_DATE = SYSDATE explicitly
                    using (var cmdInsert = con.CreateCommand())
                    {
                        cmdInsert.CommandText = @"
                    UPDATE MAAF_INT_CRF_RECOMMEND
                    SET coord_id = :coord_id,
                        coord_remarks = :coord_remarks,
                        coor_recom_date = SYSDATE
                    WHERE module_id = :module_id
                      AND coord_id IS NULL";

                        cmdInsert.Parameters.Add("coord_id", CoordId);
                        cmdInsert.Parameters.Add("coord_remarks", CoordRemarks);
                        cmdInsert.Parameters.Add("module_id", CRFId);

                        cmdInsert.ExecuteNonQuery();
                    }

                    // Update CRF status to 2
                    using (var cmdUpdate = con.CreateCommand())
                    {
                        cmdUpdate.CommandText = @"
                    UPDATE MAAF_INT_CRF_MASTERTBL 
                    SET Status = 9  
                    WHERE module_id = :module_id";

                        cmdUpdate.Parameters.Add("module_id", CRFId);
                        cmdUpdate.ExecuteNonQuery();
                    }
                }

                TempData["Success"] = "Return saved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "An error occurred: " + ex.Message;
            }

            return RedirectToAction("CRF_CoordTitle"); // or your main page
        }


        [HttpGet]
        public ActionResult GetCRFProgressPartial(int module_id)
        {
            var model = new CRFProgressModel();

            string query = @"
    SELECT
                            M.module_id, 
                            M.module_title, 
                            M.moduletype, 
                            M.modulename, 
                            M.status,
                            M.requirementdesc,
                            M.submittedby,
                            E.emp_name AS submittedby_name,
                            M.submitteddate,
                            R.bh_recom_date,
                            R.coor_recom_date,
                            R.tech_recom_date,
                            A.cfo_approv_date,
                            A.ceo_approv_date,
                            A.CFO_ID,
                            A.CEO_ID,
                            E_CFO.emp_name AS cfo_name,
                            E_CEO.emp_name AS ceo_name,
                            C.entered_date AS crf_created_date,
                            ASG.assign_date,
                            DEV.start_dt,
                            DEV.pause_dt,
                            DEV.complete_dt,
                            Q.qa_assigneddate AS crf_verifieddate,
                            Q.qa_startdate,
                            Q.qa_enddate,
                            Q.qa_verified_dt,
                            R.BH_ID,
                            E_BH.emp_name AS bh_name,
                            R.COORD_ID,
                            E_COOR.emp_name AS coor_name,
                            R.TECH_ID,
                            E_TECH.emp_name AS tech_name,
                            UAT.UAT_SENT_DT,
                            UAT.CLIENT_UAT_DT,
                            UAT.UAT_STATUS,
                            PROD.PROD_DT,
                            PROD.PROD_STATUS,
                            PROD.RELEASE_SENT_DT,
                            PROD.RELEASE_VER_DT,
                            PROD.CRF_CLOSE_DT,

                            CASE
                                WHEN M.status = 1 THEN 'CRF Requested'
                                WHEN M.status = 2 THEN 'Recommended by BH'
                                WHEN M.status = 3 THEN 'Recommended by Coordinator'
                                WHEN M.status = 4 THEN 'Recommended by Tech Lead'
                                WHEN M.status = 5 THEN 'Approved by CFO'
                                WHEN M.status = 6 THEN 'Approved by CEO'
                                WHEN M.status = 8 THEN 'Rejected by BH'
                                WHEN M.status = 9 THEN 'Returned by Coordinator'
                                WHEN M.status = 10 THEN 'Returned by Tech Lead'
                                WHEN M.status = 11 THEN 'Rejected by CFO'
                                WHEN M.status = 12 THEN 'Rejected by CEO'
                                WHEN M.status = 13 THEN 'Returned by CFO'
                                WHEN M.status = 14 THEN 'Returned by CEO'
                                WHEN M.status = 15 THEN 'CRF Created'
                                WHEN M.status = 16 THEN 'CRF Assigned'
                                WHEN M.status = 17 THEN 'Development Started'
                                WHEN M.status = 18 THEN 'Development Paused'
                                WHEN M.status = 19 THEN 'CRF Tasks In-Progress'
                                WHEN M.status = 20 THEN 'CRF Completed'
                                WHEN M.status = 21 THEN 'CRF Verified by Tech Lead'
                                WHEN M.status = 22 THEN 'Moved to QA'
                                WHEN M.status = 23 THEN 'QA Completed'
                                WHEN M.status = 24 THEN 'Test Summary Created'
                                WHEN M.status = 25 THEN 'QA Sent for Verification'
                                WHEN M.status = 26 THEN 'UAT Sent'
                                WHEN M.status = 27 THEN 'UAT Confirmed'
                                WHEN M.status = 28 THEN 'UAT Returned'
                                ELSE 'Unknown Status'
                            END AS status_label,

                            CASE
                                WHEN M.status IN(1) THEN 1
                                WHEN M.status IN(2) THEN 2
                                WHEN M.status IN(3) THEN 3
                                WHEN M.status IN(4) THEN 4
                                WHEN M.status IN(5) THEN 5
                                WHEN M.status IN(6) THEN 6
                                WHEN M.status = 15 THEN 7
                                WHEN M.status = 16 THEN 8
                                WHEN M.status = 17 THEN 9
                                WHEN M.status = 18 THEN 10
                                WHEN M.status = 19 THEN 11
                                WHEN M.status = 20 THEN 12
                                WHEN M.status = 21 THEN 13
                                WHEN M.status = 22 THEN 14
                                WHEN M.status = 23 THEN 15
                                WHEN M.status = 24 THEN 16
                                WHEN M.status = 25 THEN 17
                                WHEN M.status = 26 THEN 18
                                WHEN M.status = 27 THEN 19
                                WHEN M.status = 28 THEN 20
                                WHEN M.status = 29 THEN 21
                                WHEN M.status IN(8, 9) THEN 2
                                WHEN M.status = 10 THEN 3
                                WHEN M.status IN(11, 13) THEN 4
                                WHEN M.status IN(12, 14) THEN 5
                                ELSE 0
                            END AS current_step,

                            CASE
                                WHEN M.status IN(8, 11, 12) THEN 'danger'
                                WHEN M.status IN(9, 10, 13, 14) THEN 'warning'
                                WHEN M.status IN(15, 16, 17, 18, 19, 20, 21, 22) THEN 'info'
                                WHEN M.status = 23 THEN 'success'
                                WHEN M.status = 24 THEN 'success'
                                WHEN M.status = 25 THEN 'primary'
                                WHEN M.status = 26 THEN 'primary'
                                WHEN M.status = 27 THEN 'success'
                                WHEN M.status = 28 THEN 'warning'
                                WHEN M.status = 29 THEN 'success'
                                WHEN M.status IN(1, 2, 3, 4, 5, 6) THEN 'success'
                                ELSE 'secondary'
                            END AS color_code

                        FROM MAAF_INT_CRF_MASTERTBL M
                        LEFT JOIN MAAF_INT_CRF_RECOMMEND R ON M.module_id = R.module_id
                        LEFT JOIN MAAF_INT_CRF_APPROVAL A ON M.module_id = A.module_id
                        LEFT JOIN MAAF_INT_CRF_CREATION C ON M.module_id = C.module_id
                        LEFT JOIN MAAF_INT_CRF_QADETAILS Q ON M.module_id = Q.module_id
                        LEFT JOIN EMPLOYEE_MASTER E ON M.submittedby = E.emp_code
                        LEFT JOIN EMPLOYEE_MASTER E_BH ON R.BH_ID = E_BH.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_COOR ON R.COORD_ID = E_COOR.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_TECH ON R.TECH_ID = E_TECH.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_CFO ON A.CFO_ID = E_CFO.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER E_CEO ON A.CEO_ID = E_CEO.EMP_CODE
                        LEFT JOIN MAAF_INT_CRF_UATDETAILS UAT ON M.module_id = UAT.module_id
                        LEFT JOIN MAAF_INT_CRF_PRODDETAILS PROD ON M.module_id = PROD.module_id

                        LEFT JOIN MAAF_INT_CRF_ASSIGN ASG ON C.crf_id = ASG.crf_id
                        LEFT JOIN (
                        SELECT 
                            a.crf_id,
                            MAX(d.start_dt) AS start_dt,
                            MAX(d.pause_dt) AS pause_dt,
                            MAX(d.complete_dt) AS complete_dt
                        FROM MAAF_INT_CRF_ASSIGN a
                        JOIN MAAF_INT_CRF_DEVELOPERTASK d ON a.task_id = d.task_id
                        GROUP BY a.crf_id) DEV ON C.crf_id = DEV.crf_id
                            WHERE M.module_id = :module_id";


            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();

            using (var con = new OracleConnection(mdh.conStr1))
            {
                con.Open();
                using (var cmd = new OracleCommand(query, con))
                {
                    cmd.Parameters.Add(new OracleParameter("module_id", module_id));

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model.module_id = Convert.ToInt32(reader["module_id"]);
                            model.Module_Title = reader["module_title"].ToString();
                            model.ModuleType = reader["moduletype"].ToString();
                            model.ModuleName = reader["modulename"].ToString();
                            model.Status = Convert.ToInt32(reader["status"]);
                            model.Status_Label = reader["status_label"].ToString();
                            model.Current_Step = Convert.ToInt32(reader["current_step"]);
                            model.Color_Code = reader["color_code"].ToString();
                            model.Requirement_Desc = reader["requirementdesc"]?.ToString();

                            model.Submitted_Date = reader["submitteddate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["submitteddate"]);
                            model.BH_Recom_Date = reader["bh_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["bh_recom_date"]);
                            model.Coor_Recom_Date = reader["coor_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["coor_recom_date"]);
                            model.Tech_Recom_Date = reader["tech_recom_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["tech_recom_date"]);
                            model.CFO_Approve_Date = reader["cfo_approv_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["cfo_approv_date"]);
                            model.CEO_Approve_Date = reader["ceo_approv_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ceo_approv_date"]);
                            model.CRF_Created_Date = reader["crf_created_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["crf_created_date"]);
                            model.Assign_Date = reader["assign_date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["assign_date"]);
                            model.Start_Date = reader["start_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["start_dt"]);
                            model.Pause_Date = reader["pause_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["pause_dt"]);
                            model.Complete_Date = reader["complete_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["complete_dt"]);
                            model.CRF_Verified_Date = reader["crf_verifieddate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["crf_verifieddate"]);
                            model.QA_Start_Date = reader["qa_startdate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["qa_startdate"]);
                            model.QA_End_Date = reader["qa_enddate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["qa_enddate"]);
                            model.QA_Verified_Date = reader["qa_verified_dt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["qa_verified_dt"]);

                            model.Submitted_By_Code = reader["submittedby"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["submittedby"]);
                            model.Submitted_By_Name = reader["submittedby_name"]?.ToString();

                            model.BH_ID = reader["BH_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["BH_ID"]);
                            model.BH_Name = reader["bh_name"]?.ToString();

                            model.COOR_ID = reader["COORD_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["COORD_ID"]);
                            model.COOR_Name = reader["coor_name"]?.ToString();

                            model.TECH_ID = reader["TECH_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["TECH_ID"]);
                            model.TECH_Name = reader["tech_name"]?.ToString();

                            model.CFO_ID = reader["CFO_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["CFO_ID"]);
                            model.CFO_Name = reader["cfo_name"]?.ToString();

                            model.CEO_ID = reader["CEO_ID"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["CEO_ID"]);
                            model.CEO_Name = reader["ceo_name"]?.ToString();

                            model.UAT_Sent_Date = reader["UAT_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UAT_SENT_DT"]);
                            model.Client_UAT_Date = reader["CLIENT_UAT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CLIENT_UAT_DT"]); // ✅ new line
                            model.Prod_Date = reader["PROD_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["PROD_DT"]);

                            model.UAT_Status = reader["UAT_STATUS"] == DBNull.Value ? null : reader["UAT_STATUS"].ToString();
                            model.Prod_Status = reader["PROD_STATUS"] == DBNull.Value ? null : reader["PROD_STATUS"].ToString();

                            model.Release_Sent_Date = reader["RELEASE_SENT_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RELEASE_SENT_DT"]);
                            model.Release_Ver_Date = reader["RELEASE_VER_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["RELEASE_VER_DT"]);
                            model.CRF_Close_Date = reader["CRF_CLOSE_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CRF_CLOSE_DT"]);

                        }
                    }
                }
            }

            return PartialView("GetCRFProgressPartial", model);
        }




        [HttpGet]
        public ActionResult CRFProgress()
        {
            List<SelectBrsTitle> moduleList = new List<SelectBrsTitle>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = "SELECT DISTINCT module_id, module_title FROM MAAF_INT_CRF_MASTERTBL m";
                    OracleCommand cmd = new OracleCommand(query, con);

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string CRFTitle = reader["module_title"].ToString();
                            moduleList.Add(new SelectBrsTitle
                            {
                                Text = reader["module_title"].ToString(),
                                Value = reader["module_id"].ToString()
                            });
                        }
                    }

                    con.Close();
                }

                return View(moduleList);
            }
            catch (Exception ex)
            {
                return View(new List<SelectBrsTitle>());
            }
        }

        public ActionResult DailyWorkForm_Coordi()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Coord_DailyWorkSubmit(CoordDailyWorkForm model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int coordId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    foreach (var task in model.Tasks)
                    {
                        using (var cmd = con.CreateCommand())
                        {
                            cmd.CommandText = @"
                        INSERT INTO MAAF_INT_CRF_DEVDAILYWORK
                          (Daily_Id, workdate, work_name, status, starttime, endtime, work_description, emp_id)
                        VALUES
                          (seq_DailyID.NEXTVAL,
                           :WorkDate,
                           :WorkName,
                           :Status,
                           TO_DATE(:StartTime, 'HH24:MI'),
                           TO_DATE(:EndTime, 'HH24:MI'),
                           :Description,
                           :EmpId)";

                            cmd.Parameters.Add("WorkDate", OracleDbType.Date).Value = model.WorkDate;
                            cmd.Parameters.Add("WorkName", OracleDbType.Varchar2).Value = task.WorkName;
                            cmd.Parameters.Add("Status", OracleDbType.Varchar2).Value = task.Status;

                            cmd.Parameters.Add("startTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.StartTime) ? null : task.StartTime;
                            cmd.Parameters.Add("endTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.EndTime) ? null : task.EndTime;
                            cmd.Parameters.Add("Description", OracleDbType.Varchar2).Value = task.WorkDescription;
                            cmd.Parameters.Add("EmpId", OracleDbType.Int32).Value = coordId;

                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                TempData["Success"] = "Daily work saved successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error: " + ex.Message;
            }

            return RedirectToAction("DailyWorkForm_Coordi");
        }


        [HttpGet]
        public ActionResult GetDailyWorkList()
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int userId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (var con = new OracleConnection(constr))
                {
                    con.Open();

                    string sql = @"
                SELECT Daily_Id, workdate, work_name, status, starttime, endtime, work_description
                FROM MAAF_INT_CRF_DEVDAILYWORK
                WHERE emp_id = :empId
                ORDER BY workdate ASC";

                    using (var cmd = new OracleCommand(sql, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empId", userId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            var list = new List<CoordinatorDailyWorkItem>();

                            while (reader.Read())
                            {
                                list.Add(new CoordinatorDailyWorkItem
                                {
                                    WorkId = !reader.IsDBNull(0) ? reader.GetInt32(0) : 0,
                                    WorkDate = !reader.IsDBNull(1) ? reader.GetDateTime(1) : DateTime.MinValue,
                                    WorkName = !reader.IsDBNull(2) ? reader.GetString(2) : string.Empty,
                                    Status = !reader.IsDBNull(3) ? reader.GetString(3) : string.Empty,
                                    StartTime = !reader.IsDBNull(4) ? reader.GetDateTime(4).ToString("HH:mm") : string.Empty,
                                    EndTime = !reader.IsDBNull(5) ? reader.GetDateTime(5).ToString("HH:mm") : string.Empty,
                                    WorkDescription = !reader.IsDBNull(6) ? reader.GetString(6) : string.Empty
                                });
                            }

                            var grouped = list
                                .GroupBy(x => x.WorkDate.Date)
                                .OrderByDescending(g => g.Key)
                                .ToList();

                            return PartialView("Coordinator_DailyWorkPartial", grouped);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"<p>Error retrieving data: {ex.Message}</p>");
            }
        }

        [HttpGet]
        public ActionResult MonthlyReport()
        {
            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            List<BRSViewModel> brsList = new List<BRSViewModel>();

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;

                    cmd.CommandText = @"
SELECT m.MODULENAME,
       m.MODULE_TITLE,
       c.CRF_ID,
       
       CASE TRIM(m.STATUS)
         WHEN '1' THEN
          'CRF Requested'
         WHEN '2' THEN
          'on progress for aprroval'
         WHEN '3' THEN
          'on progress for aprroval'
         WHEN '4' THEN
          'on progress for aprroval'
         WHEN '5' THEN
          'on progress for aprroval'
         WHEN '6' THEN
          'on progress for aprroval'
         WHEN '8' THEN
          'Rejected'
         WHEN '9' THEN
          'on progress for aprroval'
         WHEN '10' THEN
          'on progress for aprroval'
         WHEN '11' THEN
          'Rejected'
         WHEN '12' THEN
          'Rejected'
         WHEN '13' THEN
          'on progress for aprroval'
         WHEN '14' THEN
          'on progress for aprroval'
         WHEN '15' THEN
          'Aprroved'
         WHEN '16' THEN
          'Development to be started'
         WHEN '17' THEN
          'Development in progress'
         WHEN '18' THEN
          'Development in progress'
         WHEN '19' THEN
          'Development In-Progress'
         WHEN '20' THEN
          'Development Completed'
         WHEN '21' THEN
          'Verified by Tech Lead'
         WHEN '22' THEN
          'QA in progress '
         WHEN '23' THEN
          'QA Completed'
         WHEN '24' THEN
          'QA in progress'
         WHEN '25' THEN
          'QA verified by tech lead' 
         WHEN '26' THEN
          'UAT Sent'
         WHEN '27' THEN
          'UAT Confirmed'
         WHEN '28' THEN
          'UAT Returned'
         WHEN '29' THEN
          'Production Success'
         WHEN '30' THEN
          'Release Sent'
         WHEN '31' THEN
          'Released (Live)'
         WHEN '32' THEN
          'Closed'
         ELSE
          'Unknown'
       END AS STATUS_NAME,
       
       m.SUBMITTEDDATE AS REQUESTED_DATE,
       c.TARGET_DATE   AS TARGET_DATE,
       
       req.EMP_NAME      AS REQUESTED_BY_NAME,
       dept.DEP_NAME     AS REQUESTED_BY_DEPT,
       assigner.EMP_NAME AS ASSIGNED_BY_NAME,
       devemp.EMP_NAME   AS DEVELOPER_NAME

  FROM MASSET.MAAF_INT_CRF_MASTERTBL m
  LEFT JOIN MASSET.MAAF_INT_CRF_CREATION c
    ON m.MODULE_ID = c.MODULE_ID

  LEFT JOIN MASSET.EMPLOYEE_MASTER req
    ON TO_NUMBER(m.SUBMITTEDBY) = req.EMP_CODE

  LEFT JOIN MASSET.DEPARTMENT_MST dept
    ON req.DEPARTMENT_ID = dept.DEP_ID

  LEFT JOIN MASSET.EMPLOYEE_MASTER assigner
    ON c.ENTERED_BY = assigner.EMP_CODE

  LEFT JOIN MASSET.EMPLOYEE_MASTER devemp
    ON TO_NUMBER(c.DEVELOPER) = devemp.EMP_CODE

/* WHERE c.target_date >= :fromDate
   AND c.target_date < :toDatePlusOne*/
   where m.status not in  (0,32,8,11,12)
   
 ORDER BY m.SUBMITTEDDATE DESC";

                    //cmd.Parameters.Add("fromDate", OracleDbType.Date).Value = fromDate.Date;
                    //cmd.Parameters.Add("toDatePlusOne", OracleDbType.Date).Value = toDate.Date.AddDays(1);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            brsList.Add(new BRSViewModel
                            {
                                CRF_ID = reader["CRF_ID"]?.ToString(),

                                ModuleName = reader["MODULENAME"]?.ToString(),
                                Module_Title = reader["MODULE_TITLE"]?.ToString(),
                                StatusText = reader["STATUS_NAME"]?.ToString(),

                                SubmittedDate = reader["REQUESTED_DATE"] == DBNull.Value
                                    ? DateTime.MinValue
                                    : Convert.ToDateTime(reader["REQUESTED_DATE"]),

                                ExpectedDate = reader["TARGET_DATE"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["TARGET_DATE"]),

                                SubmittedByName = reader["REQUESTED_BY_NAME"]?.ToString(),
                                RequestedByDepartment = reader["REQUESTED_BY_DEPT"]?.ToString(),
                                AssignedByName = reader["ASSIGNED_BY_NAME"]?.ToString(),
                                DeveloperName = reader["DEVELOPER_NAME"]?.ToString()
                            });
                        }
                    }
                }
            }

            ViewBag.IsPost = true;
            return View(brsList);
        }


        [HttpGet]
        public ActionResult DownloadCoordinatorWorkExcel()
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int userId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                List<CoordinatorDailyWorkItem> workItems = new List<CoordinatorDailyWorkItem>();

                using (var con = new OracleConnection(constr))
                {
                    con.Open();

                    string sql = @"
                SELECT Daily_Id,
                       workdate,
                       work_name,
                       status,
                       starttime,
                       endtime,
                       work_description
                FROM MAAF_INT_CRF_DEVDAILYWORK
                WHERE emp_id = :empId
                ORDER BY workdate DESC";

                    using (var cmd = new OracleCommand(sql, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empId", userId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                workItems.Add(new CoordinatorDailyWorkItem
                                {
                                    WorkId = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                                    WorkDate = reader.IsDBNull(1) ? DateTime.MinValue : reader.GetDateTime(1),
                                    WorkName = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                    Status = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                    StartTime = reader.IsDBNull(4) ? "" : reader.GetDateTime(4).ToString("HH:mm"),
                                    EndTime = reader.IsDBNull(5) ? "" : reader.GetDateTime(5).ToString("HH:mm"),
                                    WorkDescription = reader.IsDBNull(6) ? "" : reader.GetString(6)
                                });
                            }
                        }
                    }
                }

                using (var workbook = new XLWorkbook())
                {
                    var ws = workbook.Worksheets.Add("Coordinator Work");

                    // Header
                    ws.Cell(1, 1).Value = "Work ID";
                    ws.Cell(1, 2).Value = "Date";
                    ws.Cell(1, 3).Value = "Work Name";
                    ws.Cell(1, 4).Value = "Status";
                    ws.Cell(1, 5).Value = "Start Time";
                    ws.Cell(1, 6).Value = "End Time";
                    ws.Cell(1, 7).Value = "Work Description";

                    // Header Style
                    var headerRange = ws.Range(1, 1, 1, 7);
                    headerRange.Style.Font.Bold = true;

                    int row = 2;

                    foreach (var item in workItems)
                    {
                        ws.Cell(row, 1).Value = item.WorkId;
                        ws.Cell(row, 2).Value = item.WorkDate.ToString("dd-MMM-yyyy");
                        ws.Cell(row, 3).Value = item.WorkName;
                        ws.Cell(row, 4).Value = item.Status;
                        ws.Cell(row, 5).Value = item.StartTime;
                        ws.Cell(row, 6).Value = item.EndTime;
                        ws.Cell(row, 7).Value = item.WorkDescription;

                        row++;
                    }

                    ws.Columns().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);

                        return File(
                            stream.ToArray(),
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "CoordinatorDailyWork.xlsx");
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error generating Excel: " + ex.Message);
            }
        }


    }
}