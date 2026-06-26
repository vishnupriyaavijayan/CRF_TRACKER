using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using System.Web.Services.Description;
using Antlr.Runtime;
using CRF_TRACKER.App_Code;
using CRF_TRACKER.Models;
using Dapper;
using Oracle.ManagedDataAccess.Client;
using CRF_TRACKER.Attributes;
using Oracle.ManagedDataAccess.Client;
using System.Text;
using System.Web.Mvc;

namespace CRF_TRACKER.Controllers
{
   
    [RoleAuthorize("Developer")]
    public class DeveloperController : Controller
    {
        static DataSet ds = null;
        OracleCommand com = new OracleCommand();

        public string conStr1;
        public string constr;
        OracleDataReader dr;
        private DateTime parsedDate;

        // GET: Developer
        public ActionResult Index()
        {
            return View();
        }

        //public ActionResult Developer_Dashboard()

        //{
        //    return View();
        //}

        [HttpGet]
        public ActionResult Developer_Dashboard()
        {
            string currentUserId = Convert.ToString(Session["user_id"]);

            int completed = 0, pending = 0, started = 0, paused = 0;
            int pendingQACount = 0, startedQACount = 0, completedQACount = 0;

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // ✅ 1. Get Completed CRF Count
                    using (OracleCommand cmdCompleted = con.CreateCommand())
                    {
                        cmdCompleted.CommandText = @"
                    SELECT COUNT(*) FROM MAAF_INT_CRF_ASSIGN A
                    INNER JOIN MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                    WHERE C.DEVELOPER = :userId
                      AND C.STATUS = 1 AND A.STATUS = 3";

                        cmdCompleted.Parameters.Add(new OracleParameter("userId", currentUserId));

                        object result = cmdCompleted.ExecuteScalar();
                        completed = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                    }


                    // 🔸 Get count of Assigned Pending CRFs (A.STATUS = 0)
                    using (OracleCommand cmdPending = con.CreateCommand())
                    {
                        cmdPending.BindByName = true;
                        cmdPending.CommandText = @"
                    SELECT COUNT(*) 
                    FROM MAAF_INT_CRF_ASSIGN A
                    INNER JOIN MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                    WHERE C.DEVELOPER = :userId 
                      AND C.STATUS = 1 
                      AND A.STATUS = 0";

                        cmdPending.Parameters.Add(new OracleParameter("userId", currentUserId));

                        object result = cmdPending.ExecuteScalar();
                        pending = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                    }

                    // 🔸 Get count of Started CRFs (A.STATUS = 1)
                    using (OracleCommand cmdStarted = con.CreateCommand())
                    {
                        cmdStarted.BindByName = true;
                        cmdStarted.CommandText = @"
                    SELECT COUNT(*) 
                    FROM MAAF_INT_CRF_ASSIGN A
                    INNER JOIN MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                    WHERE C.DEVELOPER = :userId 
                      AND C.STATUS = 1 
                      AND A.STATUS = 1";

                        cmdStarted.Parameters.Add(new OracleParameter("userId", currentUserId));

                        object result = cmdStarted.ExecuteScalar();
                        started = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                    }

                    // ✅ Paused CRFs (A.STATUS = 2)
                    using (OracleCommand cmdPaused = con.CreateCommand())
                    {
                        cmdPaused.BindByName = true;
                        cmdPaused.CommandText = @"
                    SELECT COUNT(*) 
                    FROM MAAF_INT_CRF_ASSIGN A
                    INNER JOIN MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                    WHERE C.DEVELOPER = :userId 
                      AND C.STATUS = 1 
                      AND A.STATUS = 2";

                        cmdPaused.Parameters.Add(new OracleParameter("userId", currentUserId));
                        paused = Convert.ToInt32(cmdPaused.ExecuteScalar() ?? 0);
                    }

                    // ✅ Pending QA Count (QA STATUS = 0 with JOINs)
                    using (OracleCommand cmdPendingQA = new OracleCommand(@"
                        SELECT COUNT(DISTINCT Q.CRF_ID)
                        FROM MAAF_INT_CRF_QADETAILS Q
                        INNER JOIN MAAF_INT_CRF_ASSIGN CA ON Q.CRF_ID = CA.CRF_ID
                        WHERE Q.QA_ASSIGN_TO = :userId
                          AND (Q.STATUS IS NULL OR Q.STATUS IN (0))
                          AND CA.STATUS = 5", con))
                    {
                        cmdPendingQA.Parameters.Add(new OracleParameter("userId", currentUserId));
                        object result = cmdPendingQA.ExecuteScalar();
                        pendingQACount = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                    }

                    // ✅ Started QA Count (QA STATUS = 1 with JOINs)
                    using (OracleCommand cmdStartedQA = new OracleCommand(@"
                           SELECT COUNT(DISTINCT Q.CRF_ID)
                            FROM maaf_int_crf_qadevelopers D
                            INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.CRF_ID = D.CRF_ID
                            WHERE Q.QA_Assign_To = :userId
                              AND D.STATUS = 1
                              AND Q.STATUS = 1", con))
                    {
                        cmdStartedQA.Parameters.Add(new OracleParameter("userId", currentUserId));
                        startedQACount = Convert.ToInt32(cmdStartedQA.ExecuteScalar() ?? 0);
                    }


                    // ✅ Completed QA Count (QA STATUS = 2)
                    using (OracleCommand cmdCompletedQA = new OracleCommand(@"
                        SELECT COUNT(DISTINCT Q.CRF_ID)
                            FROM maaf_int_crf_qadevelopers D
                            INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.CRF_ID = D.CRF_ID
                            WHERE Q.QA_Assign_To = :userId
                              AND D.STATUS = 2
                              AND Q.STATUS = 2", con))
                    {
                        cmdCompletedQA.Parameters.Add(new OracleParameter("userId", currentUserId));
                        completedQACount = Convert.ToInt32(cmdCompletedQA.ExecuteScalar() ?? 0);
                    }

                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            // ✅ Calculate total
            int total = completed + pending + started + paused + pendingQACount + startedQACount + completedQACount;
            if (total == 0) total = 1; // avoid divide-by-zero

            // ✅ ViewBag values
            ViewBag.CompletedCRFCount = completed;
            ViewBag.Techlead_PendingCount = pending;
            ViewBag.StartedCRFCount = started;
            ViewBag.PausedCRFCount = paused;
            ViewBag.PendingQACount = pendingQACount;
            ViewBag.StartedQACount = startedQACount;
            ViewBag.CompletedQACount = completedQACount;

            ViewBag.CompletedCRFPercentage = (double)completed * 100 / total;
            ViewBag.PendingPercentage = (double)pending * 100 / total;
            ViewBag.StartedPercentage = (double)started * 100 / total;
            ViewBag.PausedPercentage = (double)paused * 100 / total;
            ViewBag.PendingQAPercentage = (double)pendingQACount * 100 / total;
            ViewBag.StartedQAPercentage = (double)startedQACount * 100 / total;
            ViewBag.CompletedQAPercentage = (double)completedQACount * 100 / total;

            return View();
        }




        [HttpGet]
        public ActionResult AssignedPendingCRF()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);
                if (string.IsNullOrEmpty(currentUserId))
                    return RedirectToAction("Login", "Login");

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();

                using (OracleConnection con = new OracleConnection(mdh.conStr1))
                {
                    con.Open();
                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                    SELECT
                        A.TASK_ID,
                        A.CRF_ID,
                        C.MODULE_ID,                 -- ✅ REQUIRED
                        C.ASS_CRF_TITLE,
                        A.TASK_TITLE,
                        A.START_DATE,
                        A.END_DATE,
                        A.DESCRIPTION,
                        A.MAN_HOURS,
                        A.ASSIGN_DATE,
                        A.ASSIGNED_BY,
                        C.STATUS,
                        C.MODULE_TITLE,
                        C.DEVELOPER,
                        A.STATUS AS TASK_STATUS,
                        dev_emp.emp_name AS DEVELOPER_NAME
                    FROM MAAF_INT_CRF_ASSIGN A
                    INNER JOIN MAAF_INT_CRF_CREATION C 
                        ON A.CRF_ID = C.CRF_ID
                    LEFT JOIN EMPLOYEE_MASTER dev_emp 
                        ON C.DEVELOPER = dev_emp.emp_code
                    WHERE C.DEVELOPER = :userId
                      AND C.STATUS = 1
                      AND A.STATUS = 0
                    ORDER BY A.ASSIGN_DATE DESC";

                        cmd.Parameters.Add("userId", currentUserId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = reader["CRF_ID"].ToString(),
                                    module_id = reader["MODULE_ID"].ToString(),
                                    ASS_CRF_TITLE = reader["ASS_CRF_TITLE"].ToString(),
                                    TASK_TITLE = reader["TASK_TITLE"].ToString(),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = reader["DESCRIPTION"].ToString(),
                                    TASK_MANHOURS = reader["MAN_HOURS"].ToString(),
                                    ASSIGN_DATE = Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = reader["ASSIGNED_BY"].ToString(),
                                    STATUS = Convert.ToInt32(reader["STATUS"]),
                                    TASK_STATUS = reader["TASK_STATUS"].ToString(),
                                    Module_Title = reader["MODULE_TITLE"].ToString(),
                                    DEVELOPER_NAME = reader["DEVELOPER_NAME"].ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("AssignedPendingCRF", taskList);
        }




       


        [HttpPost]
        public ActionResult Developer_start(DeveloperTaskStatus model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Check if a task is already started
                    using (var checkCmd = con.CreateCommand())
                    {
                        checkCmd.CommandText = @"
                    SELECT COUNT(*) 
                    FROM MAAF_INT_CRF_DEVELOPERTASK 
                    WHERE DEVELOPER_ID = :developer_id AND STATUS = 1";

                        checkCmd.Parameters.Add("developer_id", developerId);

                        int ongoingTaskCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (ongoingTaskCount > 0)
                        {
                            TempData["Warning"] = "You already have a started task. Complete it before starting a new one.";
                            return RedirectToAction("AssignedPendingCRF");
                        }
                    }

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Insert into DEVELOPERTASK
                            using (var insertCmd = con.CreateCommand())
                            {
                                insertCmd.Transaction = trans;

                                insertCmd.CommandText = @"
                            INSERT INTO MAAF_INT_CRF_DEVELOPERTASK (
                                UPDATE_ID,
                                DEVELOPER_ID, 
                                TASK_ID, 
                                TASK_DESCRIPTION, 
                                START_DT,  
                                STATUS
                            ) VALUES (
                                SEQ_UPDATE_ID.NEXTVAL,
                                :developer_id,
                                :task_id, 
                                :task_description,
                                :start_dt, 
                                1
                            )";

                                insertCmd.Parameters.Add("developer_id", developerId);
                                insertCmd.Parameters.Add("task_id", model.TaskId);
                                insertCmd.Parameters.Add("task_description", model.TaskDescription ?? "");
                                insertCmd.Parameters.Add("start_dt", model.StartDate);

                                insertCmd.ExecuteNonQuery();
                            }

                            // 2. Update CRF_ASSIGN status = 1
                            using (var updateAssignCmd = con.CreateCommand())
                            {
                                updateAssignCmd.Transaction = trans;

                                updateAssignCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_ASSIGN
                            SET STATUS = 1
                            WHERE TASK_ID = :task_id";

                                updateAssignCmd.Parameters.Add("task_id", model.TaskId);
                                updateAssignCmd.ExecuteNonQuery();
                            }

                            // 3. Fetch CRF_ID from CRF_ASSIGN
                            int crfId = 0;
                            using (var getCrfCmd = con.CreateCommand())
                            {
                                getCrfCmd.Transaction = trans;

                                getCrfCmd.CommandText = @"
                            SELECT CRF_ID
                            FROM MAAF_INT_CRF_ASSIGN
                            WHERE TASK_ID = :task_id";

                                getCrfCmd.Parameters.Add("task_id", model.TaskId);

                                var result = getCrfCmd.ExecuteScalar();
                                if (result != null)
                                {
                                    crfId = Convert.ToInt32(result);
                                }
                                else
                                {
                                    throw new Exception("CRF_ID not found for the given TASK_ID.");
                                }
                            }

                            // 4. Fetch MODULE_ID from CRF_CREATION using CRF_ID
                            int moduleId = 0;
                            using (var getModuleCmd = con.CreateCommand())
                            {
                                getModuleCmd.Transaction = trans;

                                getModuleCmd.CommandText = @"
                            SELECT MODULE_ID
                            FROM MAAF_INT_CRF_CREATION
                            WHERE CRF_ID = :crf_id";

                                getModuleCmd.Parameters.Add("crf_id", crfId);

                                var moduleResult = getModuleCmd.ExecuteScalar();
                                if (moduleResult != null)
                                {
                                    moduleId = Convert.ToInt32(moduleResult);
                                }
                                else
                                {
                                    throw new Exception("MODULE_ID not found for the given CRF_ID.");
                                }
                            }

                            // 5. Update MASTERTBL using MODULE_ID, set STATUS = 17
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;

                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 17
                            WHERE MODULE_ID = :module_id";

                                updateMasterCmd.Parameters.Add("module_id", moduleId);

                                int rowsAffected = updateMasterCmd.ExecuteNonQuery();
                                if (rowsAffected == 0)
                                {
                                    throw new Exception("No rows updated in MAAF_INT_MASTERTBL. Possibly invalid MODULE_ID.");
                                }
                            }

                            trans.Commit();
                            TempData["Success"] = "Task marked as started successfully.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            TempData["Error"] = "Transaction error: " + ex.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
            }

            return RedirectToAction("AssignedPendingCRF");
        }



        [HttpGet]
        public ActionResult StartedCRFList()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);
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
                        A.TASK_ID,
                        A.CRF_ID,
                        C.ASS_CRF_TITLE,
                        A.TASK_TITLE,
                        A.START_DATE,
                        A.END_DATE,
                        A.DESCRIPTION,
                        A.MAN_HOURS,
                        A.ASSIGN_DATE,
                        A.ASSIGNED_BY,
                        C.STATUS,
                        C.module_title,
                        C.DEVELOPER,
                        A.STATUS AS TASK_STATUS,
                        dev_emp.emp_name AS DEVELOPER_NAME,
                        DT.START_DT AS DEV_START_DATE,
                        DT.TASK_DESCRIPTION AS START_TASK_DESCRIPTION,
                        DT.DEVELOPER_ID,
                        DT_EMP.emp_name AS START_TASK_DEVELOPER_NAME  
                    FROM
                        MAAF_INT_CRF_ASSIGN A
                    INNER JOIN
                        MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                    LEFT JOIN
                        MAAF_INT_CRF_MASTERTBL M ON C.module_id = M.module_id
                    LEFT JOIN
                        EMPLOYEE_MASTER dev_emp ON C.DEVELOPER = dev_emp.emp_code
                    LEFT JOIN
                        MAAF_INT_CRF_DEVELOPERTASK DT ON A.TASK_ID = DT.TASK_ID
                    LEFT JOIN
                        EMPLOYEE_MASTER DT_EMP ON DT.DEVELOPER_ID = DT_EMP.EMP_CODE   
                    WHERE
                        C.DEVELOPER = :userId 
                        AND C.STATUS = 1 AND A.STATUS = 1
                    ORDER BY
                        A.ASSIGN_DATE DESC";

                        cmd.Parameters.Add(new OracleParameter("userId", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = reader["TASK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = Convert.ToString(reader["CRF_ID"]),
                                    ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                    TASK_TITLE = Convert.ToString(reader["TASK_TITLE"]),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                    TASK_MANHOURS = Convert.ToString(reader["MAN_HOURS"]),
                                    ASSIGN_DATE = reader["ASSIGN_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = Convert.ToString(reader["ASSIGNED_BY"]),
                                    TASK_STATUS = reader["TASK_STATUS"] == DBNull.Value ? "" : Convert.ToString(reader["TASK_STATUS"]),
                                    Module_Title = Convert.ToString(reader["module_title"]),
                                    DEVELOPER_NAME = Convert.ToString(reader["DEVELOPER_NAME"]),
                                    DEVSTART_DATE = reader["DEV_START_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_START_DATE"]),
                                    START_DESCR = Convert.ToString(reader["START_TASK_DESCRIPTION"]),
                                    DEVSTARTER_NAME = Convert.ToString(reader["START_TASK_DEVELOPER_NAME"]),
                                });
                            }
                        }
                    }
                }

                // --- THE FIX: GROUPING BY TASK_ID ---
                // This takes the list we just built and ensures each TASK_ID only appears once.
                // It selects the record with the most recent DEVSTART_DATE.
                var uniqueTaskList = taskList
                    .GroupBy(t => t.TASK_ID)
                    .Select(g => g.OrderByDescending(t => t.DEVSTART_DATE).First())
                    .ToList();

                return View("StartedCRFList", uniqueTaskList);
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }
        } 
        


        

        [HttpPost]
        public ActionResult Developer_Pause(DeveloperTaskStatus model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Update DEVELOPERTASK with pause info
                            using (var pauseCmd = con.CreateCommand())
                            {
                                pauseCmd.Transaction = trans;

                                pauseCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_DEVELOPERTASK
                            SET 
                                PAUSE_DT = :pause_dt,
                                TASK_PAUSE_DESCR = :pause_descr,
                                STATUS = 2
                            WHERE 
                                TASK_ID = :task_id 
                                AND DEVELOPER_ID = :developer_id";

                                pauseCmd.Parameters.Add("pause_dt", model.PauseDate);
                                pauseCmd.Parameters.Add("pause_descr", model.PauseDescription ?? "");
                                pauseCmd.Parameters.Add("task_id", model.TaskId);
                                pauseCmd.Parameters.Add("developer_id", developerId);

                                pauseCmd.ExecuteNonQuery();
                            }

                            // 2. Update CRF_ASSIGN status to 2
                            using (var updateAssignCmd = con.CreateCommand())
                            {
                                updateAssignCmd.Transaction = trans;

                                updateAssignCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_ASSIGN
                            SET STATUS = 2
                            WHERE TASK_ID = :task_id";

                                updateAssignCmd.Parameters.Add("task_id", model.TaskId);
                                updateAssignCmd.ExecuteNonQuery();
                            }

                            // 3. Fetch CRF_ID using TASK_ID
                            int crfId = 0;
                            using (var getCrfCmd = con.CreateCommand())
                            {
                                getCrfCmd.Transaction = trans;

                                getCrfCmd.CommandText = @"
                            SELECT CRF_ID
                            FROM MAAF_INT_CRF_ASSIGN
                            WHERE TASK_ID = :task_id";

                                getCrfCmd.Parameters.Add("task_id", model.TaskId);

                                var result = getCrfCmd.ExecuteScalar();
                                if (result != null)
                                {
                                    crfId = Convert.ToInt32(result);
                                }
                                else
                                {
                                    throw new Exception("CRF_ID not found for the given TASK_ID.");
                                }
                            }

                            // 4. Fetch MODULE_ID using CRF_ID from MAAF_INT_CRF_CREATION
                            int moduleId = 0;
                            using (var getModuleCmd = con.CreateCommand())
                            {
                                getModuleCmd.Transaction = trans;

                                getModuleCmd.CommandText = @"
                            SELECT MODULE_ID 
                            FROM MAAF_INT_CRF_CREATION 
                            WHERE CRF_ID = :crf_id";

                                getModuleCmd.Parameters.Add("crf_id", crfId);

                                var moduleResult = getModuleCmd.ExecuteScalar();
                                if (moduleResult != null)
                                {
                                    moduleId = Convert.ToInt32(moduleResult);
                                }
                                else
                                {
                                    throw new Exception("MODULE_ID not found for the given CRF_ID.");
                                }
                            }

                            // 5. Update MASTERTBL using MODULE_ID, set STATUS = 18
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;

                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 18
                            WHERE MODULE_ID = :module_id";

                                updateMasterCmd.Parameters.Add("module_id", moduleId);

                                int rowsAffected = updateMasterCmd.ExecuteNonQuery();
                                if (rowsAffected == 0)
                                {
                                    throw new Exception("No rows updated in MAAF_INT_MASTERTBL. Possibly invalid MODULE_ID.");
                                }
                            }

                            trans.Commit();
                            TempData["Success"] = "Task paused successfully.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            TempData["Error"] = "Database error: " + ex.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
            }

            return RedirectToAction("StartedCRFList");
        }



        [HttpGet]
        public ActionResult PausedCRFList()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();

            try
            {

                string currentUserId = Convert.ToString(Session["user_id"]);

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
                                        A.TASK_ID,
                                        A.CRF_ID,
                                        C.ASS_CRF_TITLE,
                                        A.TASK_TITLE,
                                        A.START_DATE,
                                        A.END_DATE,
                                        A.DESCRIPTION,
                                        A.MAN_HOURS,
                                        A.ASSIGN_DATE,
                                        A.ASSIGNED_BY,
                                        C.STATUS,
                                        C.module_title,
                                        C.DEVELOPER,
                                        A.STATUS AS TASK_STATUS,
                                        dev_emp.emp_name AS DEVELOPER_NAME,
                                        DT.PAUSE_DT AS DEV_PAUSE_DATE,
                                        DT.TASK_PAUSE_DESCR AS PAUSE_TASK_DESCRIPTION,
                                        DT.DEVELOPER_ID,
                                        DT_EMP.emp_name AS PAUSE_TASK_DEVELOPER_NAME  
                                    FROM
                                        MAAF_INT_CRF_ASSIGN A
                                    INNER JOIN
                                        MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                                    LEFT JOIN
                                        MAAF_INT_CRF_MASTERTBL M ON C.module_id = M.module_id
                                    LEFT JOIN
                                        EMPLOYEE_MASTER dev_emp ON C.DEVELOPER = dev_emp.emp_code
                                    LEFT JOIN
                                        MAAF_INT_CRF_DEVELOPERTASK DT ON A.TASK_ID = DT.TASK_ID
                                    LEFT JOIN
                                        EMPLOYEE_MASTER DT_EMP ON DT.DEVELOPER_ID = DT_EMP.EMP_CODE   
                                    WHERE
                                        C.DEVELOPER = :userId 
                                        AND C.STATUS = 1 AND A.STATUS = 2
                                    ORDER BY
                                        A.ASSIGN_DATE DESC";



                        cmd.Parameters.Add(new OracleParameter("userId", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = reader["TASK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = Convert.ToString(reader["CRF_ID"]),
                                    ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                    TASK_TITLE = Convert.ToString(reader["TASK_TITLE"]),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                    TASK_MANHOURS = Convert.ToString(reader["MAN_HOURS"]),
                                    ASSIGN_DATE = reader["ASSIGN_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = Convert.ToString(reader["ASSIGNED_BY"]),
                                    TASK_STATUS = reader["TASK_STATUS"] == DBNull.Value ? "" : Convert.ToString(reader["TASK_STATUS"]),
                                    Module_Title = Convert.ToString(reader["module_title"]),
                                    DEVELOPER_NAME = Convert.ToString(reader["DEVELOPER_NAME"]),
                                    DEVPAUSE_DATE = reader["DEV_PAUSE_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_PAUSE_DATE"]),
                                    PAUSE_DESCR = Convert.ToString(reader["PAUSE_TASK_DESCRIPTION"]),
                                    DEVPAUSE_NAME = Convert.ToString(reader["PAUSE_TASK_DEVELOPER_NAME"]),
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("PausedCRFList", taskList); // Make sure your partial view accepts List<CRFAssignModel>
        }

        [HttpPost]
        public ActionResult Developer_Restart(DeveloperTaskStatus model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Move current paused task data to History table
                            using (var historyCmd = con.CreateCommand())
                            {
                                historyCmd.Transaction = trans;
                                historyCmd.CommandText = @"
                            INSERT INTO MAAF_INT_CRF_DEVTASK_HISTORY (TASK_ID, DEVELOPER_ID, START_DT, TASK_DESCRIPTION)
                            SELECT TASK_ID, DEVELOPER_ID, START_DT, TASK_DESCRIPTION 
                            FROM MAAF_INT_CRF_DEVELOPERTASK 
                            WHERE TASK_ID = :task_id AND DEVELOPER_ID = :dev_id";
                                historyCmd.Parameters.Add("task_id", model.TaskId);
                                historyCmd.Parameters.Add("dev_id", developerId);
                                historyCmd.ExecuteNonQuery();
                            }

                            // 2. Update DEVELOPERTASK: Set status to 1 (Started) and set new Start Date
                            using (var restartCmd = con.CreateCommand())
                            {
                                restartCmd.Transaction = trans;
                                restartCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_DEVELOPERTASK
                            SET START_DT = :start_dt, STATUS = 1, PAUSE_DT = NULL, TASK_PAUSE_DESCR = NULL
                            WHERE TASK_ID = :task_id AND DEVELOPER_ID = :dev_id";
                                restartCmd.Parameters.Add("start_dt", model.StartDate);
                                restartCmd.Parameters.Add("task_id", model.TaskId);
                                restartCmd.Parameters.Add("dev_id", developerId);
                                restartCmd.ExecuteNonQuery();
                            }

                            // 3. Update ASSIGN table: Set status to 1 (Started)
                            using (var updateAssignCmd = con.CreateCommand())
                            {
                                updateAssignCmd.Transaction = trans;
                                updateAssignCmd.CommandText = "UPDATE MAAF_INT_CRF_ASSIGN SET STATUS = 1 WHERE TASK_ID = :task_id";
                                updateAssignCmd.Parameters.Add("task_id", model.TaskId);
                                updateAssignCmd.ExecuteNonQuery();
                            }

                            // 4. Update MASTERTBL: Set status to 17 (Development Started) 
                            // This is what fixes the "Development Paused" bug in Project Progress
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;
                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 17
                            WHERE MODULE_ID = (
                                SELECT C.MODULE_ID 
                                FROM MAAF_INT_CRF_CREATION C
                                JOIN MAAF_INT_CRF_ASSIGN A ON C.CRF_ID = A.CRF_ID
                                WHERE A.TASK_ID = :task_id
                            )";
                                updateMasterCmd.Parameters.Add("task_id", model.TaskId);
                                updateMasterCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                            TempData["Success"] = "Task restarted successfully.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            throw ex;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
            }

            return RedirectToAction("PausedCRFList");
        }

       

        [HttpPost]
        public ActionResult Developer_Complete(DeveloperTaskStatus model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Update DEVELOPERTASK
                            using (var pauseCmd = con.CreateCommand())
                            {
                                pauseCmd.Transaction = trans;
                                pauseCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_DEVELOPERTASK
                            SET 
                                COMPLETE_DT = :complete_dt,
                                TASK_COMPLETE_DESCR = :complete_descr,
                                STATUS = 3
                            WHERE 
                                TASK_ID = :task_id 
                                AND DEVELOPER_ID = :developer_id";

                                pauseCmd.Parameters.Add("complete_dt", model.CompleteDate);
                                pauseCmd.Parameters.Add("complete_descr", model.CompletedDescription ?? "");
                                pauseCmd.Parameters.Add("task_id", model.TaskId);
                                pauseCmd.Parameters.Add("developer_id", developerId);

                                pauseCmd.ExecuteNonQuery();
                            }

                            // 2. Update CRF_ASSIGN
                            using (var updateAssignCmd = con.CreateCommand())
                            {
                                updateAssignCmd.Transaction = trans;
                                updateAssignCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_ASSIGN
                            SET STATUS = 3
                            WHERE TASK_ID = :task_id";

                                updateAssignCmd.Parameters.Add("task_id", model.TaskId);
                                updateAssignCmd.ExecuteNonQuery();
                            }

                            // 3. Fetch CRF_ID from CRF_ASSIGN using TASK_ID
                            int crfId = 0;
                            using (var getCrfCmd = con.CreateCommand())
                            {
                                getCrfCmd.Transaction = trans;
                                getCrfCmd.CommandText = @"
                            SELECT CRF_ID 
                            FROM MAAF_INT_CRF_ASSIGN 
                            WHERE TASK_ID = :task_id";

                                getCrfCmd.Parameters.Add("task_id", model.TaskId);

                                var result = getCrfCmd.ExecuteScalar();
                                if (result != null)
                                {
                                    crfId = Convert.ToInt32(result);
                                }
                                else
                                {
                                    throw new Exception("CRF_ID not found for the given TASK_ID.");
                                }
                            }

                            // 4. Fetch MODULE_ID from MAAF_INT_CRF_CREATION using CRF_ID
                            int moduleId = 0;
                            using (var getModuleCmd = con.CreateCommand())
                            {
                                getModuleCmd.Transaction = trans;
                                getModuleCmd.CommandText = @"
                            SELECT MODULE_ID 
                            FROM MAAF_INT_CRF_CREATION 
                            WHERE CRF_ID = :crf_id";

                                getModuleCmd.Parameters.Add("crf_id", crfId);

                                var moduleResult = getModuleCmd.ExecuteScalar();
                                if (moduleResult != null)
                                {
                                    moduleId = Convert.ToInt32(moduleResult);
                                }
                                else
                                {
                                    throw new Exception("MODULE_ID not found for the given CRF_ID.");
                                }
                            }

                            // 5. Update STATUS = 19 in MASTERTBL using MODULE_ID
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;
                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 19
                            WHERE MODULE_ID = :module_id";

                                updateMasterCmd.Parameters.Add("module_id", moduleId);

                                int rowsAffected = updateMasterCmd.ExecuteNonQuery();
                                if (rowsAffected == 0)
                                {
                                    throw new Exception("No rows updated in MAAF_INT_MASTERTBL. Possibly invalid MODULE_ID.");
                                }
                            }

                            trans.Commit();
                            TempData["Success"] = "Task completed successfully.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            TempData["Error"] = "Database error: " + ex.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
            }

            return RedirectToAction("StartedCRFList");
        }


        [HttpGet]
        public ActionResult CompletedCRFList()
        {
            List<AssignCRF> taskList = new List<AssignCRF>();

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);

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
                                  A.TASK_ID,
                                  A.CRF_ID,
                                  C.ASS_CRF_TITLE,
                                  A.TASK_TITLE,
                                  A.START_DATE,
                                  A.END_DATE,
                                  A.DESCRIPTION,
                                  A.MAN_HOURS,
                                  A.ASSIGN_DATE,
                                  A.ASSIGNED_BY,
                                  C.STATUS,
                                  C.module_title,
                                  C.DEVELOPER,
                                  A.STATUS AS TASK_STATUS,
                                  dev_emp.emp_name AS DEVELOPER_NAME,
                                  DT.COMPLETE_DT AS DEV_COMPLETE_DATE,
                                  DT.TASK_COMPLETE_DESCR AS COMPLETE_TASK_DESCRIPTION,
                                  DT.DEVELOPER_ID,
                                  DT_EMP.emp_name AS COMPLETE_TASK_DEVELOPER_NAME  
                              FROM
                                  MAAF_INT_CRF_ASSIGN A
                              INNER JOIN
                                  MAAF_INT_CRF_CREATION C ON A.CRF_ID = C.CRF_ID
                              LEFT JOIN
                                  MAAF_INT_CRF_MASTERTBL M ON C.module_id = M.module_id
                              LEFT JOIN
                                  EMPLOYEE_MASTER dev_emp ON C.DEVELOPER = dev_emp.emp_code
                              LEFT JOIN
                                  MAAF_INT_CRF_DEVELOPERTASK DT ON A.TASK_ID = DT.TASK_ID
                              LEFT JOIN
                                  EMPLOYEE_MASTER DT_EMP ON DT.DEVELOPER_ID = DT_EMP.EMP_CODE   
                              WHERE
                                  C.DEVELOPER = :userId 
                                  AND C.STATUS = 1 AND A.STATUS = 3
                              ORDER BY
                                  A.ASSIGN_DATE DESC";

                        cmd.Parameters.Add(new OracleParameter("userId", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                taskList.Add(new AssignCRF
                                {
                                    TASK_ID = reader["TASK_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TASK_ID"]),
                                    crf_id = Convert.ToString(reader["CRF_ID"]),
                                    ASS_CRF_TITLE = Convert.ToString(reader["ASS_CRF_TITLE"]),
                                    TASK_TITLE = Convert.ToString(reader["TASK_TITLE"]),
                                    START_DATE = reader["START_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["START_DATE"]),
                                    END_DATE = reader["END_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["END_DATE"]),
                                    TASK_DESCRIPTION = Convert.ToString(reader["DESCRIPTION"]),
                                    TASK_MANHOURS = Convert.ToString(reader["MAN_HOURS"]),
                                    ASSIGN_DATE = reader["ASSIGN_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["ASSIGN_DATE"]),
                                    ASSIGNED_BY = Convert.ToString(reader["ASSIGNED_BY"]),
                                    TASK_STATUS = reader["TASK_STATUS"] == DBNull.Value ? "" : Convert.ToString(reader["TASK_STATUS"]),
                                    Module_Title = Convert.ToString(reader["module_title"]),
                                    DEVELOPER_NAME = Convert.ToString(reader["DEVELOPER_NAME"]),
                                    DEVCOMPLETE_DATE = reader["DEV_COMPLETE_DATE"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_COMPLETE_DATE"]),
                                    COMPLETE_DESCR = Convert.ToString(reader["COMPLETE_TASK_DESCRIPTION"]),
                                    DEVCOMPLETE_NAME = Convert.ToString(reader["COMPLETE_TASK_DEVELOPER_NAME"]),
                                });
                            }
                        }
                    }
                }

               
                var uniqueTaskList = taskList
                   .GroupBy(t => t.TASK_ID)
                   .Select(g => g.OrderByDescending(t => t.DEVCOMPLETE_DATE).First())
                   .ToList();

                return View("CompletedCRFList", uniqueTaskList);
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }
        }

        

        [HttpPost]
        public ActionResult MarkCRFAsCompleted(int crfId)
        {
            if (Session["user_id"] == null)
            {
                TempData["Error"] = "Session expired. Please log in again.";
                return RedirectToAction("Login", "Login");
            }

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();

                // Step 0: Check for pending tasks in both tables
                int pendingCount = 0;
                // Step 0: Check for pending tasks
                using (var checkCmd = con.CreateCommand())
                {
                    checkCmd.CommandText = @"
                SELECT 
                    (SELECT COUNT(*) 
                     FROM MAAF_INT_CRF_DEVELOPERTASK DT
                     WHERE DT.TASK_ID IN (
                         SELECT A.TASK_ID 
                         FROM MAAF_INT_CRF_ASSIGN A
                         WHERE A.CRF_ID = :crfId
                     )
                     AND DT.STATUS IN (1, 2)
                    )
                  + 
                    (SELECT COUNT(*) 
                     FROM MAAF_INT_CRF_ASSIGN 
                     WHERE CRF_ID = :crfId
                     AND STATUS IN (0,1,2)
                    )
                FROM dual";

                    checkCmd.Parameters.Add("crfId", OracleDbType.Int32).Value = crfId;

                    pendingCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (pendingCount > 0)
                    {
                        TempData["Warning"] = "There are still tasks pending under this CRF.";
                        return RedirectToAction("CompletedCRFList");
                    }
                }

                using (var trans = con.BeginTransaction())
                {
                    try
                    {
                        // Step 1: Update all tasks under this CRF to status 4
                        using (var updateTasksCmd = con.CreateCommand())
                        {
                            updateTasksCmd.Transaction = trans;
                            updateTasksCmd.CommandText = @"
                        UPDATE MAAF_INT_CRF_DEVELOPERTASK
                        SET STATUS = 4
                        WHERE TASK_ID IN (
                            SELECT TASK_ID 
                            FROM MAAF_INT_CRF_ASSIGN 
                            WHERE CRF_ID = :crfId
                        )";
                            updateTasksCmd.Parameters.Add("crfId", crfId);
                            updateTasksCmd.ExecuteNonQuery();
                        }

                        // Step 2: Update CRF_ASSIGN status to 4  
                        using (var updateAssignCmd = con.CreateCommand())
                        {
                            updateAssignCmd.Transaction = trans;
                            updateAssignCmd.CommandText = @"
                        UPDATE MAAF_INT_CRF_ASSIGN
                        SET STATUS = 4
                        WHERE CRF_ID = :crfId";
                            updateAssignCmd.Parameters.Add("crfId", crfId);
                            updateAssignCmd.ExecuteNonQuery();
                        }

                        // Step 3: Fetch MODULE_ID from CRF_CREATION
                        int moduleId = 0;
                        using (var getModuleCmd = con.CreateCommand())
                        {
                            getModuleCmd.Transaction = trans;
                            getModuleCmd.CommandText = @"
                        SELECT MODULE_ID 
                        FROM MAAF_INT_CRF_CREATION 
                        WHERE CRF_ID = :crfId";

                            getModuleCmd.Parameters.Add("crfId", crfId);
                            var moduleResult = getModuleCmd.ExecuteScalar();

                            if (moduleResult != null)
                                moduleId = Convert.ToInt32(moduleResult);
                            else
                                throw new Exception("MODULE_ID not found for the given CRF_ID.");
                        }

                        // Step 4: Update master table status to 20
                        using (var updateMasterCmd = con.CreateCommand())
                        {
                            updateMasterCmd.Transaction = trans;
                            updateMasterCmd.CommandText = @"
                        UPDATE MAAF_INT_CRF_MASTERTBL
                        SET STATUS = 20
                        WHERE MODULE_ID = :moduleId";

                            updateMasterCmd.Parameters.Add("moduleId", moduleId);

                            int rowsAffected = updateMasterCmd.ExecuteNonQuery();
                            if (rowsAffected == 0)
                                throw new Exception("No rows updated in MAAF_INT_CRF_MASTERTBL. Possibly invalid MODULE_ID.");
                        }

                        trans.Commit();
                        TempData["Success"] = "CRF marked as completed successfully.";
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        TempData["Error"] = "Database error: " + ex.Message;
                    }
                }
            }

            return RedirectToAction("CompletedCRFList");
        }

        [HttpGet]
        public ActionResult PendingQAList()
        {
            List<QADetailDto> PendingQAList = new List<QADetailDto>();

            try
            {

                string currentUserId = Convert.ToString(Session["user_id"]);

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
                        Q.Module_Id,
                        Q.CRF_Id,
                        Q.QA_StartDate,
                        Q.QA_EndDate,
                        Q.QA_Assign_To,
                        EMP1.EMP_NAME AS QA_Assign_To_Name,
                        Q.QA_AssignedDate,
                        Q.QA_Assign_By,
                        EMP2.EMP_NAME AS QA_Assign_By_Name,
                        Q.QA_Description,
                        Q.QA_Remarks,
                        TS.TEST_CASE,
                        TS.EXPECTED_RESULT,
                        CA.TASK_ID,
                        CA.TASK_TITLE,
                        CA.DESCRIPTION AS TASK_DESCRIPTION
                    FROM
                        MAAF_INT_CRF_QADETAILS Q
                    LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_Assign_To = EMP1.EMP_CODE
                    LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_Assign_By = EMP2.EMP_CODE
                    LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS ON Q.CRF_Id = TS.CRF_ID
                    LEFT JOIN MAAF_INT_CRF_ASSIGN CA ON Q.CRF_Id = CA.CRF_ID
                    WHERE
                        Q.QA_Assign_To = :userId
                        AND (Q.STATUS IS NULL OR Q.STATUS = 0)
                        AND CA.STATUS = 5";  // Optional: restrict to active/approved tasks

                        cmd.Parameters.Add(new OracleParameter("userId", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                PendingQAList.Add(new QADetailDto
                                {
                                    Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]),
                                    CRF_ID = reader["CRF_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_Id"]),
                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assign_To = Convert.ToString(reader["QA_Assign_To_Name"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assigned_By = Convert.ToString(reader["QA_Assign_By_Name"]),
                                    QA_Description = Convert.ToString(reader["QA_Description"]),
                                    QA_Remarks = Convert.ToString(reader["QA_Remarks"]),
                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString(),
                                    TASK_ID = reader["TASK_ID"] != DBNull.Value ? Convert.ToInt32(reader["TASK_ID"]) : 0,
                                    TASK_TITLE = reader["TASK_TITLE"]?.ToString(),
                                    TASK_DESCRIPTION = reader["TASK_DESCRIPTION"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("PendingQAList", PendingQAList); // Make sure your partial view accepts List<CRFAssignModel>
        }

        [HttpPost]
        public ActionResult QACompleted()
        {
            List<QADetailDto> PendingQAList = new List<QADetailDto>();

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // Step 1: Get distinct Module IDs assigned to current user
                    List<int> moduleIds = new List<int>();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                    SELECT DISTINCT MODULE_ID 
                    FROM MAAF_INT_CRF_QADETAILS 
                    WHERE QA_Assign_To = :userId";
                        cmd.Parameters.Add(new OracleParameter("userId", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                moduleIds.Add(reader["MODULE_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["MODULE_ID"]));
                            }
                        }
                    }

                    // Step 2: Loop through each module and check completion
                    foreach (var moduleId in moduleIds)
                    {
                        using (var checkCmd = con.CreateCommand())
                        {
                            checkCmd.CommandText = @"
                        SELECT COUNT(*) 
                        FROM MAAF_INT_CRF_QADETAILS 
                        WHERE MODULE_ID = :moduleId";
                            checkCmd.Parameters.Add(new OracleParameter("moduleId", moduleId));

                            int pendingCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                            if (pendingCount == 0)
                            {
                                // Step 3: All CRFs done → update status to 1
                                using (var updateCmd = con.CreateCommand())
                                {
                                    updateCmd.CommandText = @"
                                UPDATE MAAF_INT_CRF_QADETAILS
                                SET STATUS = 1
                                WHERE MODULE_ID = :moduleId";
                                    updateCmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                                    updateCmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return RedirectToAction("PendingQAList"); // Refresh updated list
        }



        [HttpPost]
        public ActionResult Dev_QAStart(int crfId, int moduleId)
        {
            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // ✅ Start a transaction
                    using (OracleTransaction trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1. Insert into maaf_int_crf_qadevelopers
                            using (var cmd = con.CreateCommand())
                            {
                                cmd.Transaction = trans; // 🔑 Link to transaction
                                cmd.CommandText = @"
                            INSERT INTO maaf_int_crf_qadevelopers (CRF_ID, MODULE_ID, DEV_QASTART, STATUS)
                            VALUES (:crfId, :moduleId, SYSDATE, 1)";
                                cmd.Parameters.Add(new OracleParameter("crfId", crfId));
                                cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                                cmd.ExecuteNonQuery();
                            }

                            // 2. Update STATUS in MAAF_INT_CRF_QADETAILS
                            using (var updateCmd = con.CreateCommand())
                            {
                                updateCmd.Transaction = trans;
                                updateCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_QADETAILS
                            SET STATUS = 1
                            WHERE CRF_ID = :crfId AND MODULE_ID = :moduleId";
                                updateCmd.Parameters.Add(new OracleParameter("crfId", crfId));
                                updateCmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                                updateCmd.ExecuteNonQuery();
                            }

                            trans.Commit(); // ✅ All good, commit transaction
                            TempData["Success"] = "QA started successfully!";
                        }
                        catch (Exception innerEx)
                        {
                            trans.Rollback(); // ❌ Something went wrong, rollback
                            TempData["Error"] = "Transaction failed: " + innerEx.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error starting QA: " + ex.Message;
            }

            return RedirectToAction("PendingQAList");
        }

        [HttpGet]
        public ActionResult DeveloperStartedQA()
        {
            List<QADetailDto> StartedQAList = new List<QADetailDto>();

            try
            {

                string currentUserId = Convert.ToString(Session["user_id"]);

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
                                        D.Module_Id,
                                        D.CRF_Id,
                                        Q.QA_StartDate,
                                        Q.QA_EndDate,
                                        Q.QA_Assign_To,
                                        EMP1.EMP_NAME AS QA_Assign_To_Name,
                                        Q.QA_AssignedDate,
                                        Q.QA_Assign_By,
                                        EMP2.EMP_NAME AS QA_Assign_By_Name,
                                        Q.QA_Description,
                                        Q.QA_Remarks,
                                        D.DEV_QAStart,

                                        -- Fields from the test summary table
                                        TS.TEST_CASE,
                                        TS.EXPECTED_RESULT
                                    FROM
                                        maaf_int_crf_qadevelopers D
                                        INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.Module_Id = D.Module_Id
                                        LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_Assign_To = EMP1.EMP_CODE
                                        LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_Assign_By = EMP2.EMP_CODE
                                        LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS ON Q.CRF_Id = TS.CRF_ID
                                    WHERE
                                        Q.QA_Assign_To = :userId
                                        AND Q.STATUS = 1 AND D.STATUS = 1";


                        cmd.Parameters.Add(new OracleParameter("userId", currentUserId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                StartedQAList.Add(new QADetailDto
                                {
                                    Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]),
                                    CRF_ID = reader["CRF_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_Id"]),
                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assign_To = Convert.ToString(reader["QA_Assign_To_Name"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assigned_By = Convert.ToString(reader["QA_Assign_By_Name"]),
                                    QA_Description = Convert.ToString(reader["QA_Description"]),
                                    QA_Remarks = Convert.ToString(reader["QA_Remarks"]),
                                    Dev_QAStart = reader["DEV_QAStart"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QAStart"]),
                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("DeveloperStartedQA", StartedQAList); // Make sure your partial view accepts List<CRFAssignModel>
        }


        [HttpGet]
        public ActionResult DeveloperCompletedQA()
        {
            List<QADetailDto> CompletedQAList = new List<QADetailDto>();

            try
            {

                string currentUserId = Convert.ToString(Session["user_id"]);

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
                                        D.Module_Id,
                                        D.CRF_Id,
                                        Q.QA_StartDate,
                                        Q.QA_EndDate,
                                        Q.QA_Assign_To,
                                        EMP1.EMP_NAME AS QA_Assign_To_Name,
                                        Q.QA_AssignedDate,
                                        Q.QA_Assign_By,
                                        EMP2.EMP_NAME AS QA_Assign_By_Name,
                                        Q.QA_Description,
                                        Q.QA_Remarks,
                                        D.DEV_QAStart,
                                        D.DEV_QACompl,
                                        D.QA_COMPLTDESCR,
                                        D.QA_RESULT,
                                        D.QA_BUG_RESULT,
                                        Q.STATUS AS QA_Status,
                                        
                                        -- Fields from the test summary table
                                        TS.TEST_CASE,
                                        TS.EXPECTED_RESULT

                                    FROM
                                        maaf_int_crf_qadevelopers D
                                        INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.Module_Id = D.Module_Id
                                        LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_Assign_To = EMP1.EMP_CODE
                                        LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_Assign_By = EMP2.EMP_CODE
                                        LEFT JOIN (SELECT * FROM (
                                            SELECT TS.* 
                                            FROM MAAF_INT_CRF_TESTSUMMARY TS 
                                            ORDER BY TS.CRF_ID) 
                                            WHERE ROWNUM = 1) 
                                            TS ON D.CRF_Id = TS.CRF_ID
                                         WHERE
                                         Q.STATUS = 2 AND D.STATUS = 2";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                CompletedQAList.Add(new QADetailDto
                                {
                                    Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]),
                                    CRF_ID = reader["CRF_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_Id"]),
                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assign_To = Convert.ToString(reader["QA_Assign_To_Name"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assigned_By = Convert.ToString(reader["QA_Assign_By_Name"]),
                                    QA_Description = Convert.ToString(reader["QA_Description"]),
                                    QA_Remarks = Convert.ToString(reader["QA_Remarks"]),
                                    Dev_QAStart = reader["DEV_QAStart"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QAStart"]),
                                    Dev_QACompl = reader["DEV_QACompl"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["DEV_QACompl"]),
                                    QA_Completion_Description = Convert.ToString(reader["QA_COMPLTDESCR"]),
                                    QA_Result = reader["QA_RESULT"].ToString(),
                                    QA_Bug_result = reader["QA_BUG_RESULT"].ToString(),
                                    QA_Status = Convert.ToString(reader["QA_Status"]),
                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("DeveloperCompletedQA", CompletedQAList); // Make sure your partial view accepts List<CRFAssignModel>
        }


        [HttpPost]
        public JsonResult Mark_QACompleted(int moduleId, FormCollection form)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    int currentUser = Convert.ToInt32(HttpContext.Session["user_id"]);

                    // collect CRF_IDs from form
                    var crfIds = form.AllKeys
                                     .Where(k => k.StartsWith("qaDetails") && k.EndsWith(".CRF_ID"))
                                     .Select(k => Convert.ToInt32(form[k]))
                                     .Distinct()
                                     .ToList();

                    // Step 1: check pending CRFs
                    var pendingCRFs = con.Query<int>(
                        @"SELECT CRF_ID 
                  FROM MAAF_INT_CRF_QADETAILS 
                  WHERE MODULE_ID = :ModuleId 
                    AND QA_ASSIGN_TO = :AssignedTo
                    AND (STATUS IS NULL OR STATUS IN (0, 1))",
                        new { ModuleId = moduleId, AssignedTo = currentUser }).ToList();

                    if (pendingCRFs.Any())
                    {
                        return Json(new
                        {
                            success = false,
                            message = "There are pending CRFs for QA in this module.",
                            pendingIds = pendingCRFs
                        });
                    }

                    // Step 2: update only CRFs with STATUS = 2 → 3
                    using (var transaction = con.BeginTransaction())
                    {
                        foreach (var crfId in crfIds)
                        {
                            var status = con.ExecuteScalar<int?>(
                                @"SELECT STATUS 
                          FROM MAAF_INT_CRF_QADETAILS 
                          WHERE MODULE_ID = :ModuleId 
                            AND QA_ASSIGN_TO = :AssignedTo 
                            AND CRF_ID = :CRFId",
                                new { ModuleId = moduleId, AssignedTo = currentUser, CRFId = crfId });

                            if (status == 2)
                            {
                                // QA status
                                con.Execute(
                                    @"UPDATE MAAF_INT_CRF_QADETAILS 
                              SET STATUS = 3
                              WHERE MODULE_ID = :ModuleId 
                                AND QA_ASSIGN_TO = :AssignedTo 
                                AND CRF_ID = :CRFId",
                                    new { ModuleId = moduleId, AssignedTo = currentUser, CRFId = crfId },
                                    transaction);

                                // Dev status
                                con.Execute(
                                    @"UPDATE maaf_int_crf_qadevelopers 
                              SET STATUS = 3 
                              WHERE MODULE_ID = :ModuleId 
                                AND CRF_ID = :CRFId",
                                    new { ModuleId = moduleId, CRFId = crfId },
                                    transaction);
                            }
                        }

                        // ✅ Step 3: Update master table status to 25
                        con.Execute(
                            @"UPDATE maaf_int_crf_mastertbl
                      SET STATUS = 25
                      WHERE MODULE_ID = :ModuleId",
                            new { ModuleId = moduleId },
                            transaction);

                        transaction.Commit();
                    }

                    return Json(new
                    {
                        success = true,
                        message = "QA Completed successfully for all applicable CRFs."
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error occurred: " + ex.Message });
            }
        }



        

        // TEST SUMMARY CREATION

        [HttpGet]
        public ActionResult Create_TestSummary(int moduleId, int crfId)
        {
            QADetailDto qaDetail = new QADetailDto
            {
                TestCases = new List<TestCaseDto>() // initialize test case list
            };

            try
            {
                string currentUserId = Convert.ToString(Session["user_id"]);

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
                    D.Module_Id,
                    D.CRF_Id,
                    Q.QA_StartDate,
                    Q.QA_EndDate,
                    Q.QA_Assign_To,
                    EMP1.EMP_NAME AS QA_Assign_To_Name,
                    Q.QA_AssignedDate,
                    Q.QA_Assign_By,
                    EMP2.EMP_NAME AS QA_Assign_By_Name,
                    Q.QA_Description,
                    Q.QA_Remarks,
                    D.DEV_QAStart,
                    Q.STATUS AS QA_Status,
                    TS.TEST_CASE,
                    TS.EXPECTED_RESULT
                FROM
                    maaf_int_crf_qadevelopers D
                    INNER JOIN MAAF_INT_CRF_QADETAILS Q ON Q.Module_Id = D.Module_Id AND Q.CRF_ID = D.CRF_ID
                    LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_Assign_To = EMP1.EMP_CODE
                    LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_Assign_By = EMP2.EMP_CODE
                    LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS ON D.CRF_Id = TS.CRF_ID
                WHERE
                    D.Module_Id = :moduleId AND D.CRF_Id = :crfId";

                        cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmd.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            bool isFirstRow = true; // ✅ FIXED: declare here

                            while (reader.Read())
                            {
                                if (isFirstRow)
                                {
                                    qaDetail.Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]);
                                    qaDetail.CRF_ID = reader["CRF_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_Id"]);
                                    qaDetail.QA_StartDate = (DateTime)reader["QA_StartDate"];
                                    qaDetail.QA_EndDate = (DateTime)reader["QA_EndDate"];
                                    qaDetail.QA_Assign_To = reader["QA_Assign_To_Name"]?.ToString();
                                    qaDetail.QA_Assigned_Date = (DateTime)reader["QA_AssignedDate"];
                                    qaDetail.QA_Assigned_By = reader["QA_Assign_By_Name"]?.ToString();
                                    qaDetail.QA_Description = reader["QA_Description"]?.ToString();
                                    qaDetail.QA_Remarks = reader["QA_Remarks"]?.ToString();
                                    qaDetail.Dev_QAStart = (DateTime)reader["DEV_QAStart"];
                                    qaDetail.QA_Status = reader["QA_Status"]?.ToString();

                                    isFirstRow = false;
                                }

                                // Add each test case
                                if (!(reader["TEST_CASE"] is DBNull))
                                {
                                    qaDetail.TestCases.Add(new TestCaseDto
                                    {
                                        TestCase = reader["TEST_CASE"]?.ToString(),
                                        ExpectedResult = reader["EXPECTED_RESULT"]?.ToString()
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            if (qaDetail.TestCases == null || !qaDetail.TestCases.Any())
            {
                return HttpNotFound("No QA detail or test cases found for the given Module and CRF ID.");
            }

            return View("Create_TestSummary", qaDetail);
        }

        
            [HttpPost]
            public ActionResult Test_Information(FormCollection form)
            {
                try
                {
                    if (Session["user_id"] == null)
                    {
                        return Json(new { success = false, message = "Session expired. Please log in again." });
                    }

                    int userId = Convert.ToInt32(Session["user_id"]);
                    MaafinDBHelper mdh = new MaafinDBHelper();
                    mdh.Connection();
                    string constr = mdh.conStr1;

                    // ✅ Map form fields
                    int moduleId = Convert.ToInt32(form["Module_Id"]);
                    int crfId = Convert.ToInt32(form["CRF_ID"]);
                    string[] testScope = form.GetValues("TestScope");
                    string testScopeStr = testScope != null ? string.Join(",", testScope) : string.Empty;

                    string testEnvironment = form["TestEnvironment"];
                    int total = Convert.ToInt32(form["Total"]);
                    int pass = Convert.ToInt32(form["Pass"]);
                    int fail = Convert.ToInt32(form["Fail"]);
                    int notExecuted = Convert.ToInt32(form["NotExecuted"]);
                    int iteration = Convert.ToInt32(form["Iteration"]);

                    // ✅ Map TestCases
                    var testCases = new List<TestCaseDto>();
                    int i = 0;
                    while (form[$"TestCases[{i}].TestCase"] != null)
                    {
                        testCases.Add(new TestCaseDto
                        {
                            TestCase = form[$"TestCases[{i}].TestCase"],
                            ExpectedResult = form[$"TestCases[{i}].ExpectedResult"],
                            ActualResult = form[$"TestCases[{i}].ActualResult"],
                            TestCaseResult = form[$"TestCases[{i}].TestCaseResult"]
                        });
                        i++;
                    }

                    using (OracleConnection con = new OracleConnection(constr))
                    {
                        con.Open();
                        using (var trans = con.BeginTransaction())
                        {
                            try
                            {
                                // 1. Insert Test Information
                                using (var cmd = con.CreateCommand())
                                {
                                    cmd.Transaction = trans;
                                    cmd.CommandText = @"
                                    INSERT INTO maaf_int_crf_testinformation (
                                        INFORMATION_ID, MODULE_ID, CRF_ID, TEST_SCOPE,
                                        TEST_ENVIRONMENT, TOTAL, PASS, FAIL, NOT_EXECUTED, ITERATION
                                    ) VALUES (
                                        INFOMATION_ID_SEQ.NEXTVAL, :module_id, :crf_id, :test_scope,
                                        :test_environment, :total, :pass, :fail, :not_executed, :iteration
                                    )";

                                    cmd.Parameters.Add("module_id", moduleId);
                                    cmd.Parameters.Add("crf_id", crfId);
                                    cmd.Parameters.Add("test_scope", testScopeStr);
                                    cmd.Parameters.Add("test_environment", testEnvironment);
                                    cmd.Parameters.Add("total", total);
                                    cmd.Parameters.Add("pass", pass);
                                    cmd.Parameters.Add("fail", fail);
                                    cmd.Parameters.Add("not_executed", notExecuted);
                                    cmd.Parameters.Add("iteration", iteration);
                                    cmd.ExecuteNonQuery();
                                }

                                // 2. Insert Prerequisites
                                using (var preqCmd = con.CreateCommand())
                                {
                                    preqCmd.Transaction = trans;
                                    preqCmd.CommandText = @"
                                    INSERT INTO maaf_int_crf_prerequisite_test (
                                        pretest, prerequisite_id, module_id, crf_id, status
                                    ) VALUES (
                                        seq_pretest_id.NEXTVAL, :pre_id, :module_id, :crf_id, :status
                                    )";

                                    for (int j = 1; j <= 6; j++)
                                    {
                                        string key = $"PrerequisiteStatus_{j}";
                                        bool isChecked = !string.IsNullOrEmpty(form[key]);
                                        int status = isChecked ? 1 : 2;

                                        preqCmd.Parameters.Clear();
                                        preqCmd.Parameters.Add("pre_id", j);
                                        preqCmd.Parameters.Add("module_id", moduleId);
                                        preqCmd.Parameters.Add("crf_id", crfId);
                                        preqCmd.Parameters.Add("status", status);

                                        preqCmd.ExecuteNonQuery();
                                    }
                                }

                                // 3. Insert Checklist
                                using (var checkCmd = con.CreateCommand())
                                {
                                    checkCmd.Transaction = trans;
                                    checkCmd.CommandText = @"
                                    INSERT INTO maaf_int_crf_checkcov_test (
                                        CHECKTEST_ID, CHECKLIST_ID, MODULE_ID, CRF_ID, STATUS
                                    ) VALUES (
                                        seq_checktest_id.NEXTVAL, :checklist_id, :module_id, :crf_id, :status
                                    )";

                                    for (int j = 1; j <= 10; j++)
                                    {
                                        string key = $"Checklist_Status_{j}";
                                        if (!string.IsNullOrEmpty(form[key]))
                                        {
                                            checkCmd.Parameters.Clear();
                                            checkCmd.Parameters.Add("checklist_id", j);
                                            checkCmd.Parameters.Add("module_id", moduleId);
                                            checkCmd.Parameters.Add("crf_id", crfId);
                                            checkCmd.Parameters.Add("status", form[key]);
                                            checkCmd.ExecuteNonQuery();
                                        }
                                    }
                                }

                                // 4. Update Test Cases
                                if (testCases.Count > 0)
                                {
                                    using (var updateTestResultCmd = con.CreateCommand())
                                    {
                                        updateTestResultCmd.Transaction = trans;
                                        updateTestResultCmd.CommandText = @"
                                        UPDATE MAAF_INT_CRF_TESTSUMMARY
                                        SET Actual_Result = :actual_result,
                                            Testcase_Result = :testcase_result
                                        WHERE MODULE_ID = :module_id
                                          AND CRF_ID = :crf_id
                                          AND TEST_CASE = :test_case";

                                        foreach (var test in testCases)
                                        {
                                            updateTestResultCmd.Parameters.Clear();
                                            updateTestResultCmd.Parameters.Add("actual_result", test.ActualResult ?? "");
                                            updateTestResultCmd.Parameters.Add("testcase_result", test.TestCaseResult ?? "");
                                            updateTestResultCmd.Parameters.Add("module_id", moduleId);
                                            updateTestResultCmd.Parameters.Add("crf_id", crfId);
                                            updateTestResultCmd.Parameters.Add("test_case", test.TestCase);
                                            updateTestResultCmd.ExecuteNonQuery();
                                        }
                                    }
                                }

                                // 5. Update QA Developers
                                using (var cmd = con.CreateCommand())
                                {
                                    cmd.Transaction = trans;
                                    string qaDescription = form["QA_Completion_Description"];
                                    string qaResult = form["QA_Result"];
                                    string qaBugResult = form["QA_Bug_result"];

                                    cmd.CommandText = @"
                                    UPDATE maaf_int_crf_qadevelopers
                                    SET DEV_QACOMPL = SYSDATE,
                                        QA_COMPLTDESCR = :qaDescription,
                                        QA_RESULT = :qaResult,
                                        QA_BUG_RESULT = :qaBugResult,
                                        STATUS = 2
                                    WHERE CRF_ID = :crfId AND MODULE_ID = :moduleId";

                                    cmd.Parameters.Add("qaDescription", qaDescription);
                                    cmd.Parameters.Add("qaResult", qaResult);
                                    cmd.Parameters.Add("qaBugResult", (object)qaBugResult ?? DBNull.Value);
                                    cmd.Parameters.Add("crfId", crfId);
                                    cmd.Parameters.Add("moduleId", moduleId);
                                    cmd.ExecuteNonQuery();
                                }

                                // 6. Update QA Details
                                using (var updateCmd = con.CreateCommand())
                                {
                                    updateCmd.Transaction = trans;
                                    updateCmd.CommandText = @"
                                    UPDATE MAAF_INT_CRF_QADETAILS
                                    SET STATUS = 2
                                    WHERE CRF_ID = :crfId AND MODULE_ID = :moduleId";

                                    updateCmd.Parameters.Add("crfId", crfId);
                                    updateCmd.Parameters.Add("moduleId", moduleId);
                                    updateCmd.ExecuteNonQuery();
                                }

                            // 7. Update CRF Master Table Status
                            using (var updateMaster = con.CreateCommand())
                            {
                                updateMaster.Transaction = trans;
                                updateMaster.CommandText = @"
                                    UPDATE maaf_int_crf_mastertbl
                                    SET STATUS = 24
                                    WHERE MODULE_ID = :moduleId";

                                updateMaster.Parameters.Add("moduleId", moduleId);
                                updateMaster.ExecuteNonQuery();
                            }

                            trans.Commit();
                                return Json(new { success = true, message = "Test Summary saved successfully." });
                            }
                            catch (Exception ex)
                            {
                                trans.Rollback();
                                return Json(new { success = false, message = "Unexpected error: " + ex.Message });
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = "Unexpected error: " + ex.Message });
                }
            }




        [HttpGet]
        [RoleAuthorize("Developer")]
        
        public ActionResult View_TestSummDev(int moduleId, int crfId)
        {
            ViewTestSummaryModel model = new ViewTestSummaryModel();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // 1. Get main test summary and QA/dev QA details (single record)
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                    SELECT
                        TI.INFORMATION_ID,
                        TI.MODULE_ID,
                        M.MODULENAME,
                        TI.CRF_ID,
                        C.ASS_CRF_TITLE,
                        TI.TEST_SCOPE,
                        TI.TEST_ENVIRONMENT,
                        TI.QA_ActualResult,
                        TI.TOTAL,
                        TI.PASS,
                        TI.FAIL,
                        TI.NOT_EXECUTED,
                        TI.ITERATION,

                        QA.QA_STARTDATE,
                        QA.QA_ENDDATE,
                        QA.QA_ASSIGN_TO,
                        EMP1.EMP_NAME AS QA_Assign_To_Name,
                        QA.QA_ASSIGNEDDATE,
                        QA.QA_ASSIGN_BY,
                        EMP2.EMP_NAME AS QA_Assign_By_Name,
                        QA.QA_DESCRIPTION,
                        QA.QA_REMARKS,
                        DEV.DEV_QASTART,
                        DEV.DEV_QACOMPL,
                        DEV.QA_COMPLTDESCR,
                        DEV.QA_RESULT,
                        DEV.QA_BUG_RESULT,
                        QA.STATUS AS QA_STATUS

                    FROM MAAF_INT_CRF_TESTINFORMATION TI
                    LEFT JOIN MAAF_INT_CRF_QADETAILS QA ON QA.MODULE_ID = TI.MODULE_ID AND QA.CRF_ID = TI.CRF_ID
                    LEFT JOIN EMPLOYEE_MASTER EMP1 ON QA.QA_Assign_To = EMP1.EMP_CODE
                    LEFT JOIN EMPLOYEE_MASTER EMP2 ON QA.QA_Assign_By = EMP2.EMP_CODE
                    LEFT JOIN maaf_int_crf_qadevelopers DEV ON DEV.MODULE_ID = TI.MODULE_ID AND DEV.CRF_ID = TI.CRF_ID

                    -- Join to CRF_MASTER_TBL to get module name
                    LEFT JOIN MAAF_INT_CRF_MASTERTBL M 
                        ON M.MODULE_ID = TI.MODULE_ID

                    -- Join to MAAF_INT_CRF_CREATION to get CRF title
                    LEFT JOIN MAAF_INT_CRF_CREATION C 
                        ON C.CRF_ID = TI.CRF_ID

                    WHERE TI.MODULE_ID = :moduleId AND TI.CRF_ID = :crfId";

                        cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmd.Parameters.Add(new OracleParameter("crfId", crfId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                model.InformationId = reader["INFORMATION_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["INFORMATION_ID"]);
                                model.ModuleId = Convert.ToInt32(reader["MODULE_ID"]);
                                model.ModuleName = Convert.ToString(reader["MODULENAME"]);
                                model.CrfId = Convert.ToInt32(reader["CRF_ID"]);
                                model.CrfTitle = Convert.ToString(reader["ASS_CRF_TITLE"]);
                                model.TestScope = Convert.ToString(reader["TEST_SCOPE"]);
                                model.TestEnvironment = Convert.ToString(reader["TEST_ENVIRONMENT"]);
                                model.ActualResult = Convert.ToString(reader["QA_ActualResult"]);
                                model.Total = reader["TOTAL"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TOTAL"]);
                                model.Pass = reader["PASS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PASS"]);
                                model.Fail = reader["FAIL"] == DBNull.Value ? 0 : Convert.ToInt32(reader["FAIL"]);
                                model.NotExecuted = reader["NOT_EXECUTED"] == DBNull.Value ? 0 : Convert.ToInt32(reader["NOT_EXECUTED"]);
                                model.Iteration = reader["ITERATION"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ITERATION"]);

                                model.QA_StartDate = reader["QA_STARTDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_STARTDATE"]);
                                model.QA_EndDate = reader["QA_ENDDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_ENDDATE"]);
                                model.QA_Assign_To_Name = Convert.ToString(reader["QA_Assign_To_Name"]);
                                model.QA_AssignedDate = reader["QA_ASSIGNEDDATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["QA_ASSIGNEDDATE"]);
                                model.QA_Assign_By_Name = Convert.ToString(reader["QA_Assign_By_Name"]);
                                model.QA_Description = Convert.ToString(reader["QA_DESCRIPTION"]);
                                model.QA_Remarks = Convert.ToString(reader["QA_REMARKS"]);
                                model.QA_Status = Convert.ToString(reader["QA_STATUS"]);

                                model.Dev_QAStart = reader["DEV_QASTART"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_QASTART"]);
                                model.Dev_QACompl = reader["DEV_QACOMPL"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DEV_QACOMPL"]);
                                model.QA_CompletedDescription = Convert.ToString(reader["QA_COMPLTDESCR"]);
                                model.QA_Result = Convert.ToString(reader["QA_RESULT"]);
                                model.QA_Bug_Result = Convert.ToString(reader["QA_BUG_RESULT"]);
                            }
                        }
                    }

                    // 2. Get all Prerequisite rows
                    using (var cmdPre = con.CreateCommand())
                    {
                        cmdPre.BindByName = true;
                        cmdPre.CommandText = @"
                    SELECT t.PREREQUISITE_ID,
                                   t.STATUS,
                                   p.PREREQUISITES
                            FROM maaf_int_crf_prerequisite_test t
                            JOIN maaf_int_crf_prerequisite_mst p
                              ON t.PREREQUISITE_ID = p.PREREQUISITE_ID
                            WHERE t.MODULE_ID = :moduleId
                              AND t.CRF_ID = :crfId";

                        cmdPre.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmdPre.Parameters.Add(new OracleParameter("crfId", crfId));

                        model.Prerequisites = new List<PrerequisiteModel>();

                        using (var reader = cmdPre.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var pre = new PrerequisiteModel
                                {
                                    PrerequisiteId = reader["PREREQUISITE_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PREREQUISITE_ID"]),
                                    Status = reader["STATUS"] == DBNull.Value ? 0 : Convert.ToInt32(reader["STATUS"]),
                                    PrerequisiteText = reader["PREREQUISITES"]?.ToString() ?? ""
                                };
                                model.Prerequisites.Add(pre);
                            }
                        }
                    }

                    // 3. Get all Checklist Coverage rows
                    using (var cmdCheck = con.CreateCommand())
                    {
                        cmdCheck.BindByName = true;
                        cmdCheck.CommandText = @"
                             SELECT t.CHECKLIST_ID,
                               t.STATUS,
                               m.CHECKLIST_AREA,
                               m.POINTS
                        FROM Maaf_int_crf_CheckCov_Test t
                        JOIN maaf_int_crf_checkcov m
                          ON t.CHECKLIST_ID = m.CHECKLIST_ID
                        WHERE t.MODULE_ID = :moduleId AND t.CRF_ID = :crfId";

                        cmdCheck.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmdCheck.Parameters.Add(new OracleParameter("crfId", crfId));

                        model.ChecklistCoverages = new List<ChecklistCoverageModel>();

                        using (var reader = cmdCheck.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var check = new ChecklistCoverageModel
                                {
                                    ChecklistId = reader["CHECKLIST_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CHECKLIST_ID"]),
                                    Status = Convert.ToString(reader["STATUS"]),
                                    ChecklistArea = reader["CHECKLIST_AREA"]?.ToString() ?? "",
                                    ChecklistPoints = reader["POINTS"]?.ToString() ?? ""
                                };
                                model.ChecklistCoverages.Add(check);
                            }
                        }
                    }

                    // 4. Get all test cases and actual results from crf_testsummary
                    using (var cmdTestSummary = con.CreateCommand())
                    {
                        cmdTestSummary.BindByName = true;
                        cmdTestSummary.CommandText = @"
                            SELECT TEST_CASE, EXPECTED_RESULT, ACTUAL_RESULT, TESTCASE_RESULT
                            FROM MAAF_INT_CRF_TESTSUMMARY
                            WHERE MODULE_ID = :moduleId AND CRF_ID = :crfId";

                        cmdTestSummary.Parameters.Add(new OracleParameter("moduleId", moduleId));
                        cmdTestSummary.Parameters.Add(new OracleParameter("crfId", crfId));

                        model.TestCases = new List<TestCaseModel>();

                        using (var reader = cmdTestSummary.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var test = new TestCaseModel
                                {
                                    TestCase = reader["TEST_CASE"] == DBNull.Value ? "" : reader["TEST_CASE"].ToString(),
                                    ExpectedResult = reader["EXPECTED_RESULT"] == DBNull.Value ? "" : reader["EXPECTED_RESULT"].ToString(),
                                    ActualResult = reader["ACTUAL_RESULT"] == DBNull.Value ? "" : reader["ACTUAL_RESULT"].ToString(),
                                    TestCaseResult = reader["TESTCASE_RESULT"] == DBNull.Value ? "" : reader["TESTCASE_RESULT"].ToString()
                                };
                                model.TestCases.Add(test);
                            }
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return PartialView("Dev_Test_Summary", model);
        }

        public ActionResult DailyWorkForm()
        {
            return View();
        }


        [HttpGet]
        public ActionResult CRF_DailyWorkTitle()
        {
            var model = new CRFDailyWorkViewModel();
            model.ModuleList = new List<SelectCRFDailyWork>();
            model.DelayedTasks = new List<SelectCRFDailyWork>();

            try
            {
                string userId = Session["USER_ID"]?.ToString();

                if (string.IsNullOrEmpty(userId))
                {
                    return View(model);
                }

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    // First query: Projects assigned to developer
                    string queryProjects = @"
                SELECT CRF_ID, ASS_CRF_TITLE 
                FROM MAAF_INT_CRF_CREATION 
                WHERE ASS_CRF_TITLE IS NOT NULL 
                  AND STATUS = 1 
                  AND DEVELOPER = :userId";

                    OracleCommand cmdProjects = new OracleCommand(queryProjects, con);
                    cmdProjects.Parameters.Add(new OracleParameter("userId", userId));

                    using (OracleDataReader reader = cmdProjects.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            model.ModuleList.Add(new SelectCRFDailyWork
                            {
                                Value = reader["CRF_ID"].ToString(),
                                Text = reader["ASS_CRF_TITLE"].ToString()
                            });
                        }
                    }

                    // Second query: Delayed tasks for this developer (tasks where current date > END_DATE)
                    string queryDelayedTasks = @"
                SELECT TASK_ID, TASK_TITLE 
                FROM MAAF_INT_CRF_ASSIGN CA
                JOIN MAAF_INT_CRF_CREATION CC ON CA.CRF_ID = CC.CRF_ID
                WHERE CC.DEVELOPER = :userId
                  AND CA.STATUS = 1
                  AND TRUNC(CA.END_DATE) < TRUNC(SYSDATE)";

                    OracleCommand cmdDelayed = new OracleCommand(queryDelayedTasks, con);
                    cmdDelayed.Parameters.Add(new OracleParameter("userId", userId));

                    using (OracleDataReader readerDelayed = cmdDelayed.ExecuteReader())
                    {
                        while (readerDelayed.Read())
                        {
                            model.DelayedTasks.Add(new SelectCRFDailyWork
                            {
                                Value = readerDelayed["TASK_ID"].ToString(),
                                Text = readerDelayed["TASK_TITLE"].ToString()
                            });
                        }
                    }

                    con.Close();
                }

                return View(model);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
                return View(new CRFDailyWorkViewModel());
            }
        }


        [HttpGet]
        public ActionResult DailyWorkTask_title(string crfId, string taskId = null)
        {
            List<TaskDetails> taskList = new List<TaskDetails>();
            ViewBag.CrfId = crfId;

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    OracleCommand cmd;

                    if (!string.IsNullOrEmpty(taskId))
                    {
                        // If taskId is provided, get only that task details
                        string query = @"
                    SELECT TASK_ID, TASK_TITLE, START_DATE, END_DATE, DESCRIPTION, MAN_HOURS, STATUS
                    FROM MAAF_INT_CRF_ASSIGN
                    WHERE TASK_ID = :taskId";

                        cmd = new OracleCommand(query, con);
                        cmd.Parameters.Add(new OracleParameter("taskId", taskId));
                    }
                    else if (crfId == "today")
                    {
                        string query = @"
                    SELECT TASK_ID, TASK_TITLE, START_DATE, END_DATE, DESCRIPTION, MAN_HOURS, STATUS
                    FROM MAAF_INT_CRF_ASSIGN
                    WHERE TRUNC(:today) BETWEEN TRUNC(START_DATE) AND TRUNC(END_DATE)
                        AND STATUS = 1";

                        cmd = new OracleCommand(query, con);
                        cmd.Parameters.Add(new OracleParameter("today", OracleDbType.Date)).Value = DateTime.Now.Date;
                    }
                    else
                    {
                        string query = @"
                    SELECT TASK_ID, TASK_TITLE, START_DATE, END_DATE, DESCRIPTION, MAN_HOURS, STATUS
                    FROM MAAF_INT_CRF_ASSIGN
                    WHERE CRF_ID = :crfId AND (STATUS = 0 OR STATUS IS NULL)";

                        cmd = new OracleCommand(query, con);
                        cmd.Parameters.Add(new OracleParameter("crfId", crfId));
                    }

                    using (OracleDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            DateTime? startDate = reader["START_DATE"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(reader["START_DATE"]);

                            DateTime? endDate = reader["END_DATE"] == DBNull.Value
                                ? (DateTime?)null
                                : Convert.ToDateTime(reader["END_DATE"]);

                            taskList.Add(new TaskDetails
                            {
                                TaskId = reader["TASK_ID"].ToString(),
                                Title = reader["TASK_TITLE"].ToString(),
                                StartDate = startDate?.ToString("yyyy-MM-dd") ?? "N/A",
                                EndDate = endDate?.ToString("yyyy-MM-dd") ?? "N/A",
                                RawEndDate = endDate,
                                Description = reader["DESCRIPTION"].ToString(),
                                ManHours = reader["MAN_HOURS"].ToString()
                            });
                        }
                    }

                    con.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }

            return PartialView("DailyWorkTask_title", taskList);
        }


        [HttpGet]
        public ActionResult SearchCRF_Task(string startDate, string endDate)
        {
            List<TaskDetails> taskList = new List<TaskDetails>();

            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = @"
                SELECT TASK_ID, TASK_TITLE, START_DATE, END_DATE, DESCRIPTION, MAN_HOURS, STATUS
                FROM MAAF_INT_CRF_ASSIGN
                WHERE TRUNC(START_DATE) >= TO_DATE(:startDate, 'YYYY-MM-DD')
                  AND TRUNC(END_DATE) <= TO_DATE(:endDate, 'YYYY-MM-DD')
                  AND (STATUS = 0 OR STATUS IS NULL)";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.Parameters.Add("startDate", OracleDbType.Varchar2).Value = startDate;
                        cmd.Parameters.Add("endDate", OracleDbType.Varchar2).Value = endDate;

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                DateTime? sDate = reader["START_DATE"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["START_DATE"]);

                                DateTime? eDate = reader["END_DATE"] == DBNull.Value
                                    ? (DateTime?)null
                                    : Convert.ToDateTime(reader["END_DATE"]);

                                taskList.Add(new TaskDetails
                                {
                                    TaskId = reader["TASK_ID"].ToString(),
                                    Title = reader["TASK_TITLE"].ToString(),
                                    StartDate = sDate?.ToString("yyyy-MM-dd") ?? "N/A",
                                    EndDate = eDate?.ToString("yyyy-MM-dd") ?? "N/A",
                                    RawEndDate = eDate,
                                    Description = reader["DESCRIPTION"].ToString(),
                                    ManHours = reader["MAN_HOURS"].ToString()
                                });
                            }
                        }
                    }

                    con.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }

            return PartialView("DailyWorkTask_title", taskList);
        }


        [HttpPost]
        public ActionResult DailyWorkSubmit(int CrfId, DevDailyWorkUpdates model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            foreach (var task in model.Tasks)
                            {
                                using (var insertCmd = con.CreateCommand())
                                {
                                    insertCmd.Transaction = trans;

                                    insertCmd.CommandText = @"
                                                INSERT INTO maaf_int_crf_devdailywork (
                                                    DAILY_ID,
                                                    CRF_ID,
                                                    TASKID,
                                                    WORKDATE,
                                                    STARTTIME,
                                                    ENDTIME,
                                                    STATUS,
                                                    DELAY_REASON,
                                                    TASKDESCRIPTION
                                                )
                                                VALUES (
                                                    seq_DailyID.NEXTVAL,
                                                    :crfId,
                                                    :taskId,
                                                    SYSDATE,
                                                    TO_DATE(:startTime, 'HH24:MI'),
                                                    TO_DATE(:endTime, 'HH24:MI'),
                                                    :status,
                                                    :delayReason,
                                                    :taskDescription)";

                                    insertCmd.Parameters.Add("crfId", OracleDbType.Int32).Value = model.CrfId;
                                    insertCmd.Parameters.Add("taskId", OracleDbType.Varchar2).Value = task.TaskId ?? "";
                                    insertCmd.Parameters.Add("startTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.StartTime) ? null : task.StartTime;
                                    insertCmd.Parameters.Add("endTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.EndTime) ? null : task.EndTime;
                                    insertCmd.Parameters.Add("status", OracleDbType.Varchar2).Value = task.Status ?? "";
                                    insertCmd.Parameters.Add("delayReason", OracleDbType.Varchar2).Value = model.DelayReason ?? "";
                                    insertCmd.Parameters.Add("taskDescription", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(model.TaskDescription) ? null : model.TaskDescription;

                                    insertCmd.ExecuteNonQuery();
                                }

                                // ✅ If task is marked as completed, update MAAF_INT_CRF_ASSIGN status to 10
                                if (!string.IsNullOrEmpty(task.Status) && task.Status.Trim().ToLower() == "completed")
                                {
                                    using (var updateCmd = con.CreateCommand())
                                    {
                                        updateCmd.Transaction = trans;

                                        updateCmd.CommandText = @"
                                                    UPDATE MAAF_INT_CRF_ASSIGN
                                                    SET STATUS = 10
                                                    WHERE TASK_ID = :taskId AND CRF_ID = :crfId";

                                        updateCmd.Parameters.Add("taskId", OracleDbType.Varchar2).Value = task.TaskId ?? "";
                                        updateCmd.Parameters.Add("crfId", OracleDbType.Int32).Value = model.CrfId;

                                        updateCmd.ExecuteNonQuery();
                                    }
                                }

                                // ✅ If task is marked as completed, update MAAF_INT_CRF_ASSIGN status to 10
                                if (!string.IsNullOrEmpty(task.Status) && task.Status.Trim().ToLower() == "completed")
                                {
                                    using (var updateCmd = con.CreateCommand())
                                    {
                                        updateCmd.Transaction = trans;

                                        updateCmd.CommandText = @"
                                                    UPDATE MAAF_INT_CRF_CREATION
                                                    SET STATUS = 10
                                                    WHERE TASK_ID = :taskId AND CRF_ID = :crfId";

                                        updateCmd.Parameters.Add("taskId", OracleDbType.Varchar2).Value = task.TaskId ?? "";
                                        updateCmd.Parameters.Add("crfId", OracleDbType.Int32).Value = model.CrfId;

                                        updateCmd.ExecuteNonQuery();
                                    }
                                }

                            }


                            // Insert additional tasks
                            if (model.AdditionalTasks != null)
                            {
                                foreach (var addTask in model.AdditionalTasks)
                                {
                                    using (var insertCmd = con.CreateCommand())
                                    {
                                        insertCmd.Transaction = trans;

                                        insertCmd.CommandText = @"
                                INSERT INTO maaf_int_crf_devdailywork (
                                    DAILY_ID,
                                    CRF_ID,
                                    ADDITIONAL_TASKS,
                                    WORKDATE,
                                    AD_STARTTIME,
                                    AD_ENDTIME,
                                    AD_STATUS,
                                    AD_COMMENTS,
                                    DELAY_REASON
                                )
                                VALUES (
                                    seq_DailyID.NEXTVAL,
                                    :crfId,
                                    :additionalTask,
                                    SYSDATE,
                                    TO_DATE(:adStartTime, 'HH24:MI'),
                                    TO_DATE(:adEndTime, 'HH24:MI'),
                                    :adStatus,
                                    :adComments,
                                    :delayReason)";

                                        insertCmd.Parameters.Add("crfId", OracleDbType.Int32).Value = model.CrfId;
                                        insertCmd.Parameters.Add("additionalTask", OracleDbType.Varchar2).Value = addTask.ADTaskTitle ?? "";

                                        insertCmd.Parameters.Add("adStartTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(addTask.ADStartTime) ? null : addTask.ADStartTime;
                                        insertCmd.Parameters.Add("adEndTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(addTask.ADEndTime) ? null : addTask.ADEndTime;

                                        insertCmd.Parameters.Add("adStatus", OracleDbType.Varchar2).Value = addTask.ADStatus ?? "";
                                        insertCmd.Parameters.Add("adComments", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(addTask.ADComments) ? null : addTask.ADComments;

                                        insertCmd.Parameters.Add("delayReason", OracleDbType.Varchar2).Value = model.DelayReason ?? "";

                                        insertCmd.ExecuteNonQuery();
                                    }
                                }
                            }

                            trans.Commit();
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Content("error|Transaction failed: " + ex.Message);
                        }
                    }
                }

                return Content("success|Daily work submitted successfully.");
            }
            catch (Exception ex)
            {
                return Content("error|Error: " + ex.Message);
            }
        }

        

        [HttpPost]
        public ActionResult DevDaily_Submit(DevDailyWorkUpdates model)
        {
            var crfId = model.CrfId;

            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            foreach (var task in model.Tasks)
                            {
                                using (var insertCmd = con.CreateCommand())
                                {
                                    insertCmd.Transaction = trans;

                                    insertCmd.CommandText = @"
                                INSERT INTO maaf_int_crf_devdailywork (
                                    DAILY_ID,
                                    CRF_ID,
                                    TASKID,
                                    WORKDATE,
                                    STARTTIME,
                                    ENDTIME,
                                    TASKDESCRIPTION,
                                    EMP_ID
                                )
                                VALUES (
                                    seq_DailyID.NEXTVAL,
                                    :crfId,
                                    :taskId,
                                    :workDate,
                                    TO_DATE(:startTime, 'HH24:MI'),
                                    TO_DATE(:endTime, 'HH24:MI'),
                                    :TaskDescription,
                                    :EmpId
                                )";

                                    insertCmd.Parameters.Add("crfId", OracleDbType.Int32).Value = model.CrfId;
                                    insertCmd.Parameters.Add("taskId", OracleDbType.Varchar2).Value = task.TaskId ?? "";
                                    insertCmd.Parameters.Add("workDate", OracleDbType.Date).Value = (object)task.WorkDate ?? DateTime.Now;
                                    insertCmd.Parameters.Add("startTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.StartTime) ? (object)DBNull.Value : task.StartTime;
                                    insertCmd.Parameters.Add("endTime", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.EndTime) ? (object)DBNull.Value : task.EndTime;
                                    insertCmd.Parameters.Add("TaskDescription", OracleDbType.Varchar2).Value = string.IsNullOrEmpty(task.WorkDescription) ? (object)DBNull.Value : task.WorkDescription;
                                    insertCmd.Parameters.Add("EmpId", OracleDbType.Int32).Value = developerId;

                                    insertCmd.ExecuteNonQuery();
                                }
                            }

                            trans.Commit();
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Content("error|Transaction failed: " + ex.Message);
                        }
                    }
                }

                return Content("success|Daily work submitted successfully.");
            }
            catch (Exception ex)
            {
                return Content("error|Error: " + ex.Message);
            }
        }
      
        [HttpGet]
        public ActionResult DownloadDevDailyWorkExcel()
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
                    SELECT Daily_Id, crf_id, taskid, workdate,
                           work_name, starttime, endtime,
                           delay_reason, taskdescription
                    FROM MAAF_INT_CRF_DEVDAILYWORK
                    WHERE emp_id = :empId
                      AND (
                            status_approv IS NULL 
                            OR status_approv = 4
                            OR status_approv = 50
                          )
                    ORDER BY workdate DESC, Daily_Id DESC";

                    using (var cmd = new OracleCommand(sql, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empId", userId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            var sb = new System.Text.StringBuilder();

                            sb.AppendLine("Work ID,CRF ID,Task ID,Task Title,Date,Start Time,End Time,Work Description");

                            while (reader.Read())
                            {
                                string workId = !reader.IsDBNull(0) ? reader.GetValue(0).ToString() : "";
                                string crfId = !reader.IsDBNull(1) ? reader.GetValue(1).ToString() : "";
                                string taskId = !reader.IsDBNull(2) ? reader.GetValue(2).ToString() : "";
                                string workDate = !reader.IsDBNull(3) ? Convert.ToDateTime(reader.GetValue(3)).ToString("dd-MMM-yyyy") : "";
                                string taskTitle = !reader.IsDBNull(7) ? reader.GetValue(7).ToString() : "";
                                string startTime = !reader.IsDBNull(5) ? Convert.ToDateTime(reader.GetValue(5)).ToString("HH:mm") : "";
                                string endTime = !reader.IsDBNull(6) ? Convert.ToDateTime(reader.GetValue(6)).ToString("HH:mm") : "";
                                string description = !reader.IsDBNull(8) ? reader.GetValue(8).ToString() : "";

                                taskTitle = "\"" + taskTitle.Replace("\"", "\"\"") + "\"";
                                description = "\"" + description.Replace("\"", "\"\"") + "\"";

                                sb.AppendLine($"{workId},{crfId},{taskId},{taskTitle},{workDate},{startTime},{endTime},{description}");
                            }

                            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(sb.ToString());

                            return File(buffer, "text/csv", "DeveloperDailyWork.csv");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error downloading Excel: " + ex.Message);
            }
        }
       


        [HttpGet]
        public ActionResult DevDailyWork_List()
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

                    // =========================
                    // 1️⃣ FETCH TASK TITLE FIRST
                    // =========================
                    string taskTitle = string.Empty;

                    using (var titleCmd = new OracleCommand(@"
                SELECT MAX(TASK_TITLE)
                FROM MAAF_INT_CRF_ASSIGN
                WHERE TASK_ID = (
                    SELECT MAX(taskid)
                    FROM MAAF_INT_CRF_DEVDAILYWORK
                    WHERE emp_id = :empId
                      AND taskid IS NOT NULL
                      AND taskid <> 0
                )", con))
                    {
                        titleCmd.Parameters.Add(new OracleParameter("empId", userId));

                        var result = titleCmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            taskTitle = result.ToString();
                        }
                    }

                    // =========================
                    // 2️⃣ FETCH DAILY WORK + CRF TITLE
                    // =========================
                    string sql = @"
                SELECT 
                    d.Daily_Id,
                    d.crf_id,
                    d.taskid,
                    d.workdate,
                    d.work_name,
                    d.starttime,
                    d.endtime,
                    d.delay_reason,
                    d.taskdescription,
                    NVL(c.MODULE_TITLE, '') AS crf_title
                FROM MAAF_INT_CRF_DEVDAILYWORK d
                LEFT JOIN MAAF_INT_CRF_CREATION c
                    ON d.crf_id = c.crf_id
                WHERE d.emp_id = :empId
                  AND (
                        d.status_approv IS NULL 
                        OR d.status_approv = 4
                        OR d.status_approv = 50
                      )
                  AND d.workdate IS NOT NULL
                ORDER BY d.workdate ASC";

                    using (var cmd = new OracleCommand(sql, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empId", userId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            var list = new List<DeveloperDailyWorkItem>();

                            while (reader.Read())
                            {
                                DateTime workDate = DateTime.MinValue;

                                if (!reader.IsDBNull(3))
                                {
                                    workDate = Convert.ToDateTime(reader.GetValue(3));
                                }

                                // ❌ Skip null / invalid / 01-Jan-0001 rows
                                if (workDate == DateTime.MinValue || workDate.Year <= 1)
                                {
                                    continue;
                                }

                                list.Add(new DeveloperDailyWorkItem
                                {
                                    WorkId = !reader.IsDBNull(0) ? Convert.ToInt32(reader.GetValue(0)) : 0,
                                    CrfId = !reader.IsDBNull(1) ? Convert.ToInt32(reader.GetValue(1)) : 0,
                                    TaskId = !reader.IsDBNull(2) ? Convert.ToInt32(reader.GetValue(2)) : 0,
                                    WorkDate = workDate,
                                    WorkName = !reader.IsDBNull(4) ? reader.GetString(4) : string.Empty,
                                    StartTime = !reader.IsDBNull(5)
                                        ? Convert.ToDateTime(reader.GetValue(5)).ToString("HH:mm")
                                        : string.Empty,
                                    EndTime = !reader.IsDBNull(6)
                                        ? Convert.ToDateTime(reader.GetValue(6)).ToString("HH:mm")
                                        : string.Empty,
                                    DelayTaskTitle = !reader.IsDBNull(7) ? reader.GetString(7) : string.Empty,
                                    WorkDescription = !reader.IsDBNull(8) ? reader.GetString(8) : string.Empty,
                                    CrfTitle = !reader.IsDBNull(9) ? reader.GetString(9) : string.Empty
                                });
                            }

                            var grouped = list
                                .Where(x => x.WorkDate != DateTime.MinValue && x.WorkDate.Year > 1)
                                .GroupBy(x => x.WorkDate.Date)
                                .OrderByDescending(g => g.Key)
                                .ToList();

                            ViewBag.TaskTitle = string.IsNullOrWhiteSpace(taskTitle)
                                ? "Daily Work Report"
                                : taskTitle;

                            return View("DevDailyWork_List", grouped);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content($"<p>Error retrieving data: {ex.Message}</p>");
            }
        }


        [HttpPost]
        public ActionResult DevDailyWork_DateApprovSubmit(string CrfId, string TaskId, DateTime RequestDate, string RequestDescription)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    return Content("Session expired. Please log in again.");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // ✅ STEP 1: Check duplicate request already exists
                            using (var duplicateCmd = con.CreateCommand())
                            {
                                duplicateCmd.Transaction = trans;
                                duplicateCmd.BindByName = true;
                                duplicateCmd.CommandText = @"
                            SELECT COUNT(*)
                            FROM MAAF_INT_CRF_DEVDAILYWORK
                            WHERE EMP_ID = :emp_id
                              AND CRF_ID = :crf_id
                              AND TRUNC(DT_OF_REQ) = TRUNC(:req_date)
                              AND STATUS_APPROV IN (1, 2)";

                                duplicateCmd.Parameters.Add("emp_id", OracleDbType.Int32).Value = developerId;
                                duplicateCmd.Parameters.Add("crf_id", OracleDbType.Varchar2).Value = CrfId ?? "";
                                duplicateCmd.Parameters.Add("req_date", OracleDbType.Date).Value = RequestDate;

                                int duplicateCount = Convert.ToInt32(duplicateCmd.ExecuteScalar());

                                if (duplicateCount > 0)
                                {
                                    trans.Rollback();
                                    return Content("Approval request already exists for this CRF and date.");
                                }
                            }

                            // ✅ STEP 2: Insert approval request
                            using (var insertCmd = con.CreateCommand())
                            {
                                insertCmd.Transaction = trans;
                                insertCmd.BindByName = true;

                                insertCmd.CommandText = @"
                            INSERT INTO MAAF_INT_CRF_DEVDAILYWORK 
                            (
                                DAILY_ID,
                                CRF_ID,
                                TASKID,
                                DT_OF_REQ,
                                REASON_FOR_REQ,
                                EMP_ID,
                                STATUS_APPROV
                            )
                            VALUES 
                            (
                                seq_DailyID.NEXTVAL,
                                :crf_id,
                                :task_id,
                                :dt_of_req,
                                :reason_for_req,
                                :emp_id,
                                :status_approv
                            )";

                                insertCmd.Parameters.Add("crf_id", OracleDbType.Varchar2).Value = CrfId ?? "";
                                insertCmd.Parameters.Add("task_id", OracleDbType.Varchar2).Value = string.IsNullOrWhiteSpace(TaskId) ? (object)DBNull.Value : TaskId;
                                insertCmd.Parameters.Add("dt_of_req", OracleDbType.Date).Value = RequestDate;
                                insertCmd.Parameters.Add("reason_for_req", OracleDbType.Varchar2).Value = RequestDescription ?? "";
                                insertCmd.Parameters.Add("emp_id", OracleDbType.Int32).Value = developerId;
                                insertCmd.Parameters.Add("status_approv", OracleDbType.Int32).Value = 1; // Pending

                                insertCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                            return Content("success");
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Content("DB ERROR: " + ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("OUTER ERROR: " + ex.Message);
            }
        }


        [HttpGet]
        public ActionResult GetDailyRequestApproval_Lists()
        {
            // Check session for user_id
            if (Session["user_id"] == null)
            {
                // Redirect or return a message, but here returning empty view
                return View(new DailyRequestApprovalViewModel());
            }

            int userId = Convert.ToInt32(Session["user_id"]);

            var approved = new List<DevDailyWorkRequest>();
            var rejected = new List<DevDailyWorkRequest>();

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                    SELECT 
                        d.Daily_Id,
                        d.emp_id,
                        d.dt_of_req,
                        d.reason_for_req,
                        e.emp_name,
                        d.status_approv
                    FROM 
                        MAAF_INT_CRF_DEVDAILYWORK d
                    JOIN 
                        EMPLOYEE_MASTER e ON d.emp_id = e.emp_code
                   WHERE 
    d.status_approv IN (2, 3)
    AND e.emp_code = :userId
                    ORDER BY 
                        d.dt_of_req DESC";

                    cmd.Parameters.Add(new OracleParameter("userId", userId));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var dtOfReq = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2);

                            var record = new DevDailyWorkRequest
                            {
                                Daily_Id = reader.GetInt32(0),
                                EmpId = reader.GetInt32(1),
                                DtOfReq = dtOfReq,
                                DtOfReqStr = dtOfReq.HasValue ? dtOfReq.Value.ToString("yyyy-MM-dd") : "",
                                ReasonForReq = reader.IsDBNull(3) ? "" : reader.GetString(3),
                                EmpName = reader.IsDBNull(4) ? "" : reader.GetString(4)
                            };

                            int status = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);

                            if (status == 2)
                                approved.Add(record);
                            else if (status == 3)
                                rejected.Add(record);
                        }
                    }
                }
            }

            // Prepare ViewModel
            var model = new DailyRequestApprovalViewModel
            {
                Approved = approved,
                Rejected = rejected
            };

            // Return the view with the data
            return View(model);
        }

        [HttpPost]
        public ActionResult InsertUpdatedDate_DailyWork(int DailyId, string CrfId, string TaskId, string TaskTitle, string TaskDescription, string StartTime, string EndTime, string Status, string WorkDate)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return Content("Session expired. Please log in again.");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            DateTime parsedWorkDate = DateTime.Parse(WorkDate);
                            DateTime? approvedReqDate = null;

                            // ✅ STEP 1: Validate approved request row only
                            using (var approvalCmd = con.CreateCommand())
                            {
                                approvalCmd.Transaction = trans;
                                approvalCmd.BindByName = true;
                                approvalCmd.CommandText = @"
                            SELECT DT_OF_REQ
                            FROM MAAF_INT_CRF_DEVDAILYWORK
                            WHERE DAILY_ID = :daily_id
                              AND EMP_ID = :emp_id
                              AND STATUS_APPROV = 2";

                                approvalCmd.Parameters.Add("daily_id", OracleDbType.Int32).Value = DailyId;
                                approvalCmd.Parameters.Add("emp_id", OracleDbType.Int32).Value = developerId;

                                using (var reader = approvalCmd.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        approvedReqDate = reader["DT_OF_REQ"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["DT_OF_REQ"]);
                                    }
                                    else
                                    {
                                        trans.Rollback();
                                        return Content("No approved request found for this entry.");
                                    }
                                }
                            }

                            // ✅ STEP 2: Ensure selected work date matches approved request date
                            if (approvedReqDate == null || approvedReqDate.Value.Date != parsedWorkDate.Date)
                            {
                                trans.Rollback();
                                return Content("Selected work date does not match the approved request date.");
                            }

                            // ✅ STEP 3: CRF must come from frontend now
                            if (string.IsNullOrWhiteSpace(CrfId))
                            {
                                trans.Rollback();
                                return Content("CRF ID is missing while saving daily work.");
                            }

                            // ✅ STEP 4: Insert NEW work entry row
                            using (var insertCmd = con.CreateCommand())
                            {
                                insertCmd.Transaction = trans;
                                insertCmd.BindByName = true;

                                insertCmd.CommandText = @"
                            INSERT INTO MAAF_INT_CRF_DEVDAILYWORK 
                            (
                                DAILY_ID,
                                CRF_ID,
                                TASKID,
                                WORKDATE,
                                STARTTIME,
                                ENDTIME,
                                STATUS,
                                DELAY_REASON,
                                TASKDESCRIPTION,
                                WORK_NAME,
                                WORK_DESCRIPTION,
                                EMP_ID,
                                STATUS_APPROV
                            ) 
                            VALUES 
                            (
                                seq_DailyID.NEXTVAL,
                                :crf_id,
                                :task_id,
                                :workdate,
                                :starttime,
                                :endtime,
                                :status,
                                :delay_reason,
                                :taskdescription,
                                :work_name,
                                :work_description,
                                :emp_id,
                                :status_approv
                            )";

                                DateTime startDateTime = parsedWorkDate.Date.Add(TimeSpan.Parse(StartTime ?? "00:00"));
                                DateTime endDateTime = parsedWorkDate.Date.Add(TimeSpan.Parse(EndTime ?? "00:00"));

                                insertCmd.Parameters.Add("crf_id", OracleDbType.Varchar2).Value = CrfId;
                                insertCmd.Parameters.Add("task_id", OracleDbType.Varchar2).Value = string.IsNullOrWhiteSpace(TaskId) ? (object)DBNull.Value : TaskId;
                                insertCmd.Parameters.Add("workdate", OracleDbType.Date).Value = parsedWorkDate;
                                insertCmd.Parameters.Add("starttime", OracleDbType.Date).Value = startDateTime;
                                insertCmd.Parameters.Add("endtime", OracleDbType.Date).Value = endDateTime;
                                insertCmd.Parameters.Add("status", OracleDbType.Varchar2).Value = Status ?? "";

                                insertCmd.Parameters.Add("delay_reason", OracleDbType.Varchar2).Value = TaskTitle ?? "";
                                insertCmd.Parameters.Add("taskdescription", OracleDbType.Varchar2).Value = TaskDescription ?? "";

                                insertCmd.Parameters.Add("work_name", OracleDbType.Varchar2).Value = TaskTitle ?? "";
                                insertCmd.Parameters.Add("work_description", OracleDbType.Varchar2).Value = TaskDescription ?? "";

                                insertCmd.Parameters.Add("emp_id", OracleDbType.Int32).Value = developerId;
                                insertCmd.Parameters.Add("status_approv", OracleDbType.Int32).Value = 50;

                                insertCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                            return Content("success");
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Content("DB ERROR: " + ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("OUTER ERROR: " + ex.Message);
            }
        }
        [HttpGet]
        public ActionResult MarkDailyWork_Updated(int dailyId)
        {
            if (Session["user_id"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            MaafinDBHelper mdh = new MaafinDBHelper();
            mdh.Connection();
            string constr = mdh.conStr1;

            using (OracleConnection con = new OracleConnection(constr))
            {
                con.Open();
                using (var cmd = con.CreateCommand())
                {
                    cmd.CommandText = @"
                UPDATE MAAF_INT_CRF_DEVDAILYWORK
                SET status_approv = 50
                WHERE Daily_Id = :dailyId";

                    cmd.Parameters.Add(new OracleParameter("dailyId", dailyId));
                    cmd.ExecuteNonQuery();
                }
            }

            return RedirectToAction("GetDailyRequestApproval_Lists");
        }

        [HttpGet]
        public ActionResult QAVerifiedModulesFor_Dev()
        {
            List<QADetailDto> verifiedQAList = new List<QADetailDto>();

            try
            {
                // 🔑 Get logged-in user id
                string currentUserId = Convert.ToString(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;

                        // ✅ ONLY CHANGE: user-id based filter added
                        cmd.CommandText = @"
                    SELECT DISTINCT
                        M.MODULE_ID AS Module_Id,
                        M.MODULETYPE AS ModuleType,
                        M.MODULENAME AS ModuleName,
                        M.MODULE_TITLE AS Module_Title,
                        M.SUBMITTEDBY AS SubmittedBy,
                        M.SUBMITTEDDATE AS SubmittedDate,

                        Q.CRF_ID AS CRF_ID,
                        Q.QA_STARTDATE AS QA_StartDate,
                        Q.QA_ENDDATE AS QA_EndDate,
                        Q.QA_ASSIGNEDDATE AS QA_AssignedDate,
                        Q.QA_ASSIGN_BY AS QA_Assign_By,
                        Q.QA_DESCRIPTION AS QA_Description,
                        Q.QA_REMARKS AS QA_Remarks,
                        Q.STATUS AS QA_Status,

                        D.DEV_QASTART AS Dev_QAStart,
                        D.DEV_QACOMPL AS Dev_QACompl,
                        D.QA_COMPLTDESCR AS QA_Completion_Description,
                        D.QA_RESULT AS QA_Result,
                        D.QA_BUG_RESULT AS QA_Bug_Result,

                        EMP1.EMP_NAME AS QA_Assign_To_Name,
                        EMP2.EMP_NAME AS QA_Assign_By_Name,

                        TS.TEST_CASE AS TEST_CASE,
                        TS.EXPECTED_RESULT AS EXPECTED_RESULT,

                        CA.TASK_ID AS TASK_ID,

                        C.DEV_START AS Dev_Start,
                        C.DEV_END AS Dev_End,
                        C.DEVELOPER AS Developer
                    FROM
                        MAAF_INT_CRF_MASTERTBL M
                        INNER JOIN MAAF_INT_CRF_QADETAILS Q ON M.MODULE_ID = Q.MODULE_ID
                        INNER JOIN maaf_int_crf_qadevelopers D 
                            ON M.MODULE_ID = D.MODULE_ID AND Q.CRF_ID = D.CRF_ID
                        LEFT JOIN EMPLOYEE_MASTER EMP1 ON Q.QA_ASSIGN_TO = EMP1.EMP_CODE
                        LEFT JOIN EMPLOYEE_MASTER EMP2 ON Q.QA_ASSIGN_BY = EMP2.EMP_CODE
                        LEFT JOIN MAAF_INT_CRF_TESTSUMMARY TS ON Q.CRF_ID = TS.CRF_ID
                        LEFT JOIN MAAF_INT_CRF_ASSIGN CA ON Q.CRF_ID = CA.CRF_ID
                        LEFT JOIN MAAF_INT_CRF_CREATION C ON M.MODULE_ID = C.MODULE_ID
                    WHERE
                        M.STATUS = 25
                        AND Q.STATUS = 4
                        AND D.STATUS = 4
                        AND C.DEVELOPER = :user_id
                    ORDER BY
                        M.MODULE_ID";

                        // ✅ Bind logged-in user id
                        cmd.Parameters.Add(
                            "user_id",
                            OracleDbType.Int32
                        ).Value = Convert.ToInt32(currentUserId);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                verifiedQAList.Add(new QADetailDto
                                {
                                    Module_Id = reader["Module_Id"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Module_Id"]),
                                    ModuleType = reader["ModuleType"]?.ToString(),
                                    ModuleName = reader["ModuleName"]?.ToString(),
                                    Module_Title = reader["Module_Title"]?.ToString(),
                                    SubmittedBy = reader["SubmittedBy"]?.ToString(),
                                    SubmittedDate = reader["SubmittedDate"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["SubmittedDate"]),

                                    CRF_ID = reader["CRF_ID"] == DBNull.Value ? 0 : Convert.ToInt32(reader["CRF_ID"]),
                                    QA_StartDate = reader["QA_StartDate"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["QA_StartDate"]),
                                    QA_EndDate = reader["QA_EndDate"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["QA_EndDate"]),
                                    QA_Assigned_Date = reader["QA_AssignedDate"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["QA_AssignedDate"]),
                                    QA_Assign_To = reader["QA_Assign_To_Name"]?.ToString(),
                                    QA_Assigned_By = reader["QA_Assign_By_Name"]?.ToString(),
                                    QA_Assigned_By_Id = reader["QA_Assign_By"] == DBNull.Value
                                        ? 0
                                        : Convert.ToInt32(reader["QA_Assign_By"]),
                                    QA_Description = reader["QA_Description"]?.ToString(),
                                    QA_Remarks = reader["QA_Remarks"]?.ToString(),
                                    QA_Status = reader["QA_Status"]?.ToString(),

                                    Dev_QAStart = reader["Dev_QAStart"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["Dev_QAStart"]),
                                    Dev_QACompl = reader["Dev_QACompl"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["Dev_QACompl"]),
                                    QA_Completion_Description = reader["QA_Completion_Description"]?.ToString(),
                                    QA_Result = reader["QA_Result"]?.ToString(),
                                    QA_Bug_result = reader["QA_Bug_Result"]?.ToString(),

                                    TEST_CASE = reader["TEST_CASE"]?.ToString(),
                                    EXPECTED_RESULT = reader["EXPECTED_RESULT"]?.ToString(),
                                    Task_ID = reader["TASK_ID"] == DBNull.Value
                                        ? (int?)null
                                        : Convert.ToInt32(reader["TASK_ID"]),

                                    Dev_Start = reader["DEV_START"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["DEV_START"]),
                                    Dev_End = reader["DEV_END"] == DBNull.Value
                                        ? DateTime.MinValue
                                        : Convert.ToDateTime(reader["DEV_END"]),
                                    Developer = reader["DEVELOPER"]?.ToString()
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }

            return View("QAVerifiedModulesFor_Dev", verifiedQAList);
        }



        [HttpGet]
       
        [RoleAuthorize("Developer")]
        public ActionResult ViewReqFile(int moduleId)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();

                using (OracleConnection con = new OracleConnection(mdh.conStr1))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                    SELECT file_data, file_type 
                    FROM maaf_int_crf_module_files 
                    WHERE module_id = :moduleId";

                        cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (reader["file_data"] == DBNull.Value)
                                    return Content("<script>alert('No file found for this module.'); window.close();</script>");

                                byte[] fileBytes = (byte[])reader["file_data"];
                                string fileType = reader["file_type"].ToString().ToLower();

                                string contentType =
                                    fileType.Contains("pdf") ? "application/pdf" :
                                    fileType.Contains("doc") ? "application/msword" :
                                    "application/octet-stream";

                                return File(fileBytes, contentType);
                            }
                        }
                    }
                }
                return HttpNotFound("File record not found in database.");
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }
        }


        [HttpGet]
       
        [RoleAuthorize("Developer")]
        public ActionResult ViewCRFFile(int moduleId)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();

                using (OracleConnection con = new OracleConnection(mdh.conStr1))
                {
                    con.Open();
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                    SELECT file_data, file_type 
                    FROM maaf_int_crf_module_files 
                    WHERE module_id = :moduleId";

                        cmd.Parameters.Add(new OracleParameter("moduleId", moduleId));

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (reader["file_data"] == DBNull.Value)
                                    return Content("<script>alert('No file found for this module.'); window.close();</script>");

                                byte[] fileBytes = (byte[])reader["file_data"];
                                string fileType = reader["file_type"].ToString().ToLower();

                                string contentType =
                                    fileType.Contains("pdf") ? "application/pdf" :
                                    fileType.Contains("doc") ? "application/msword" :
                                    "application/octet-stream";

                                return File(fileBytes, contentType);
                            }
                        }
                    }
                }

                return HttpNotFound("File record not found in database.");
            }
            catch (Exception ex)
            {
                return Content("Error: " + ex.Message);
            }
        }


        [HttpPost]
        public ActionResult InsertUAT(FormCollection form)
        {
            try
            {
                // Read form values
                var Module_id = form["Module_id"];
                var Modulename = form["Modulename"];
                var Module_Title = form["Module_Title"];
                var Modreq_dt = form["Modreq_dt"];
                var Developer = form["Developer"];
                var UAT_Sent_To = form["UAT_Sent_To"];
                var UAT_Default_Sent = form["UAT_Default_Sent"];
                var Project_Link = form["Project_Link"];
                var Credentials = form["Credentials"];
                var UAT_Description = form["UAT_Description"];

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;

                        cmd.CommandText = @"
                INSERT INTO maaf_int_crf_UATDetails (
                    UAT_ID,
                    Module_id,
                    Modulename,
                    module_title,
                    Modreq_dt,
                    developer,
                    uat_sent_to,
                    uat_default_sent,
                    uat_status,
                    PROJECT_LINK,
                    CREDENTIALS,
                    UAT_DESCRIPTION,
                    UAT_SENT_DT
                )
                VALUES (
                    seq_UAT_ID.NEXTVAL,
                    :Module_id,
                    :Modulename,
                    :module_title,
                    :Modreq_dt,
                    :developer,
                    :uat_sent_to,
                    :uat_default_sent,
                    1,
                    :PROJECT_LINK,
                    :CREDENTIALS,
                    :UAT_DESCRIPTION,
                    SYSDATE
                )";

                        cmd.Parameters.Clear();

                        cmd.Parameters.Add(new OracleParameter("Module_id", Module_id));
                        cmd.Parameters.Add(new OracleParameter("Modulename", Modulename));
                        cmd.Parameters.Add(new OracleParameter("module_title", Module_Title));
                        cmd.Parameters.Add(new OracleParameter(
                            "Modreq_dt",
                            string.IsNullOrEmpty(Modreq_dt)
                                ? (object)DBNull.Value
                                : (DateTime.TryParseExact(
                                        Modreq_dt,
                                        "dd-MM-yyyy hh:mm tt",   // change format if needed
                                        CultureInfo.InvariantCulture,
                                        DateTimeStyles.None,
                                        out parsedDate)
                                    ? (object)parsedDate
                                    : DBNull.Value)
                        ));
                        cmd.Parameters.Add(new OracleParameter("developer", Developer));
                        cmd.Parameters.Add(new OracleParameter("uat_sent_to", UAT_Sent_To));
                        cmd.Parameters.Add(new OracleParameter("uat_default_sent", UAT_Default_Sent));
                        cmd.Parameters.Add(new OracleParameter("PROJECT_LINK", Project_Link));
                        cmd.Parameters.Add(new OracleParameter("CREDENTIALS", Credentials));
                        cmd.Parameters.Add(new OracleParameter("UAT_DESCRIPTION", UAT_Description));

                        cmd.ExecuteNonQuery();

                        // Update STATUS in related tables
                        cmd.CommandText = "UPDATE MAAF_INT_CRF_MASTERTBL SET STATUS = 22 WHERE MODULE_ID = :Module_id";
                        cmd.Parameters.Clear();
                        cmd.Parameters.Add(new OracleParameter("Module_id", Module_id));
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "UPDATE MAAF_INT_CRF_QADETAILS SET STATUS = 5 WHERE MODULE_ID = :Module_id";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "UPDATE maaf_int_crf_qadevelopers SET STATUS = 5 WHERE MODULE_ID = :Module_id";
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "UPDATE maaf_int_crf_mastertbl SET STATUS = 26 WHERE MODULE_ID = :Module_id";
                        cmd.ExecuteNonQuery();
                    }
                }

                TempData["SuccessUAT"] = true;
                return RedirectToAction("QAVerifiedModulesFor_Dev");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error inserting UAT details: " + ex.Message;
                return RedirectToAction("QAVerifiedModulesFor_Dev");
            }
        }



        [HttpPost]
        public ActionResult SaveUAT_Production(ProductionInsertDto model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return RedirectToAction("Login", "Login");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            using (var insertCmd = con.CreateCommand())
                            {
                                insertCmd.Transaction = trans;

                                insertCmd.CommandText = @"
                                    INSERT INTO MAAF_INT_CRF_PRODDETAILS (
                                        PROD_ID,
                                        UAT_ID,
                                        MODULE_ID,
                                        PRODUCT_DESCR,
                                        PROD_STATUS,
                                        PROD_DT
                                    ) VALUES (
                                        PROD_SEQ.NEXTVAL,
                                        :UAT_ID,
                                        :MODULE_ID,
                                        :PRODUCT_DESCR,
                                        1,
                                        SYSDATE
                                    )";
                                insertCmd.Parameters.Add(":UAT_ID", model.UAT_ID);
                                insertCmd.Parameters.Add(":MODULE_ID", model.Module_ID);
                                insertCmd.Parameters.Add(":PRODUCT_DESCR", model.Prod_Description ?? "");

                                insertCmd.ExecuteNonQuery();
                            }

                            // Update UAT_STATUS to 3 in MAAF_INT_CRF_UATDETAILS
                            using (var updateCmd = con.CreateCommand())
                            {
                                updateCmd.Transaction = trans;

                                updateCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_UATDETAILS
                            SET UAT_STATUS = 3
                            WHERE UAT_ID = :UAT_ID";

                                updateCmd.Parameters.Add(":UAT_ID", model.UAT_ID);

                                updateCmd.ExecuteNonQuery();
                            }

                            // Update STATUS to 29 in MAAF_INT_CRF_MASTERTBL
                            using (var updateCmd = con.CreateCommand())
                            {
                                updateCmd.Transaction = trans;

                                updateCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 29
                            WHERE MODULE_ID = :MODULE_ID";

                                updateCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = model.Module_ID;

                                updateCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }

                TempData["Success"] = "Production Successfull.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error: " + ex.Message;
            }

            return RedirectToAction("GetUAT_ProductionDetails");
        }


        [HttpGet]
        public ActionResult GetUAT_ProductionDetails()
        {
            List<ProductionDisplay> productionList = new List<ProductionDisplay>();

            try
            {
                // 🔑 Logged-in developer ID
                string currentUserId = Convert.ToString(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = @"
                SELECT 
                    P.PROD_ID,
                    P.UAT_ID,
                    P.MODULE_ID,
                    M.MODULE_TITLE,
                    M.MODULENAME,
                    P.PRODUCT_DESCR,
                    P.PROD_STATUS,
                    P.PROD_DT,
                    U.UAT_SENT_DT,
                    U.CLIENT_UAT_DT,
                    U.UAT_STATUS,
                    M.STATUS
                FROM MAAF_INT_CRF_PRODDETAILS P
                LEFT JOIN MAAF_INT_CRF_UATDETAILS U 
                    ON P.UAT_ID = U.UAT_ID
                LEFT JOIN MAAF_INT_CRF_MASTERTBL M 
                    ON P.MODULE_ID = M.MODULE_ID
                LEFT JOIN MAAF_INT_CRF_CREATION C 
                    ON P.MODULE_ID = C.MODULE_ID
                WHERE 
                    U.UAT_STATUS IN (3, 4, 5, 6)
                    AND P.PROD_STATUS IN (1, 2, 3, 4)
                    AND M.STATUS IN (29, 30, 31, 32)
                    AND C.DEVELOPER = :user_id
                ORDER BY P.PROD_DT DESC";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.BindByName = true;

                        // 🔑 Bind developer ID
                        cmd.Parameters.Add(
                            "user_id",
                            OracleDbType.Int32
                        ).Value = Convert.ToInt32(currentUserId);

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                productionList.Add(new ProductionDisplay
                                {
                                    Prod_ID = Convert.ToInt32(reader["PROD_ID"]),
                                    UAT_ID = Convert.ToInt32(reader["UAT_ID"]),
                                    Module_ID = Convert.ToInt32(reader["MODULE_ID"]),
                                    Module_Title = reader["MODULE_TITLE"]?.ToString(),
                                    Module_Name = reader["MODULENAME"]?.ToString(),
                                    Product_Descr = reader["PRODUCT_DESCR"]?.ToString(),
                                    Prod_Status = reader["PROD_STATUS"] == DBNull.Value
                                        ? 0
                                        : Convert.ToInt32(reader["PROD_STATUS"]),
                                    Prod_Date = reader["PROD_DT"] == DBNull.Value
                                        ? (DateTime?)null
                                        : Convert.ToDateTime(reader["PROD_DT"]),
                                    UAT_Sent_Date = reader["UAT_SENT_DT"] == DBNull.Value
                                        ? (DateTime?)null
                                        : Convert.ToDateTime(reader["UAT_SENT_DT"]),
                                    Client_UAT_Date = reader["CLIENT_UAT_DT"] == DBNull.Value
                                        ? (DateTime?)null
                                        : Convert.ToDateTime(reader["CLIENT_UAT_DT"]),
                                    UAT_Status = reader["UAT_STATUS"] == DBNull.Value
                                        ? 0
                                        : Convert.ToInt32(reader["UAT_STATUS"]),
                                    Status = reader["STATUS"] == DBNull.Value
                                        ? 0
                                        : Convert.ToInt32(reader["STATUS"])
                                });
                            }
                        }
                    }
                }

                return View("GetUAT_ProductionDetails", productionList);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error fetching production details: " + ex.Message;
                return RedirectToAction("UATDetailsDisplayForDev");
            }
        }



        [HttpPost]
        public ActionResult MarkModuleReleased(int moduleId)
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

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();
                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // 1️⃣ Update UAT Details (UAT_STATUS = 4)
                            using (var updateUATCmd = con.CreateCommand())
                            {
                                updateUATCmd.Transaction = trans;
                                updateUATCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_UATDETAILS
                            SET UAT_STATUS = 4
                            WHERE MODULE_ID = :MODULE_ID";

                                updateUATCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateUATCmd.ExecuteNonQuery();
                            }

                            // 2️⃣ Update Production Details (PROD_STATUS = 2)
                            using (var updateProdCmd = con.CreateCommand())
                            {
                                updateProdCmd.Transaction = trans;
                                updateProdCmd.CommandText = @"
                             UPDATE MAAF_INT_CRF_PRODDETAILS
                             SET PROD_STATUS = 2,
                             RELEASE_SENT_DT = SYSDATE
                             WHERE MODULE_ID = :MODULE_ID";

                                updateProdCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateProdCmd.ExecuteNonQuery();
                            }

                            // 3️⃣ Update Master Table (STATUS = 30)
                            using (var updateMasterCmd = con.CreateCommand())
                            {
                                updateMasterCmd.Transaction = trans;
                                updateMasterCmd.CommandText = @"
                            UPDATE MAAF_INT_CRF_MASTERTBL
                            SET STATUS = 30
                            WHERE MODULE_ID = :MODULE_ID";

                                updateMasterCmd.Parameters.Add(":MODULE_ID", OracleDbType.Int32).Value = moduleId;
                                updateMasterCmd.ExecuteNonQuery();
                            }

                            trans.Commit();
                            TempData["Success"] = "Module marked as Released successfully.";
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            TempData["Error"] = "Error while updating: " + ex.Message;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Unexpected error: " + ex.Message;
            }

            return RedirectToAction("GetUAT_ProductionDetails");
        }



        [HttpGet]
        public ActionResult UATDetailsDisplayForDev()
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                List<UATInsertDto> uatList = new List<UATInsertDto>();

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    string query = @"
                SELECT 
                    UAT_ID,
                    Module_id,
                    Modulename,
                    module_title,
                    Modreq_dt,
                    developer,
                    uat_sent_to,
                    uat_default_sent,
                    uat_status,
                    PROJECT_LINK,
                    CREDENTIALS,
                    UAT_DESCRIPTION,
                    UAT_CLIENT_REPORT,
                    UAT_CLIENT_DESCR
                FROM maaf_int_crf_UATDetails
                WHERE developer = :empName
                ORDER BY UAT_ID DESC";

                    using (OracleCommand cmd = new OracleCommand(query, con))
                    {
                        cmd.Parameters.Add(new OracleParameter("empName", Session["user_id"]));
                        //cmd.Parameters.Add(new OracleParameter("empName", Session["empname"]));

                        using (OracleDataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                var dto = new UATInsertDto
                                {
                                    UAT_ID = dr["UAT_ID"] != DBNull.Value ? Convert.ToInt32(dr["UAT_ID"]) : 0,
                                    Module_id = dr["Module_id"] != DBNull.Value ? Convert.ToInt32(dr["Module_id"]) : 0,
                                    Modulename = dr["Modulename"]?.ToString(),
                                    Module_Title = dr["module_title"]?.ToString(),
                                    Modreq_dt = dr["Modreq_dt"] != DBNull.Value ? Convert.ToDateTime(dr["Modreq_dt"]) : DateTime.MinValue,
                                    Developer = dr["developer"] != DBNull.Value ? Convert.ToInt32(dr["developer"]) : 0,
                                    UAT_Sent_To = dr["uat_sent_to"] != DBNull.Value ? Convert.ToInt32(dr["uat_sent_to"]) : 0,
                                    UAT_Default_Sent = dr["uat_default_sent"]?.ToString(),
                                    UAT_Status = dr["uat_status"] != DBNull.Value ? Convert.ToInt32(dr["uat_status"]) : 0,
                                    Project_Link = dr["PROJECT_LINK"]?.ToString(),
                                    Credentials = dr["CREDENTIALS"]?.ToString(),
                                    UAT_Description = dr["UAT_DESCRIPTION"]?.ToString(),
                                    UAT_CLIENT_REPORT = dr["UAT_CLIENT_REPORT"]?.ToString(),
                                    UAT_CLIENT_DESCR = dr["UAT_CLIENT_DESCR"]?.ToString()
                                };

                                uatList.Add(dto);
                            }
                        }
                    }
                }

                return View(uatList);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error fetching UAT details: " + ex.Message;
                return View(new List<UATInsertDto>());
            }
        }


        [HttpPost]
        public ActionResult DevAdditi_Daily_Submit(DevDailyWorkUpdates model)
        {
            try
            {
                if (Session["user_id"] == null)
                {
                    TempData["Error"] = "Session expired. Please log in again.";
                    return Content("error");
                }

                int developerId = Convert.ToInt32(Session["user_id"]);

                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();
                string constr = mdh.conStr1;

                using (OracleConnection con = new OracleConnection(constr))
                {
                    con.Open();

                    using (var trans = con.BeginTransaction())
                    {
                        try
                        {
                            // Use model properties instead of undefined variables
                            using (var insertCmd = con.CreateCommand())
                            {
                                insertCmd.Transaction = trans;

                                insertCmd.CommandText = @"
                            INSERT INTO MAAF_INT_CRF_DEVDAILYWORK 
                            (Daily_Id, workdate, delay_reason, taskdescription, starttime, endtime, status, emp_id) 
                            VALUES 
                            (seq_DailyID.NEXTVAL, :workdate, :delay_reason, :taskdescription, :starttime, :endtime, :status, :emp_id)";

                                // Assuming model.WorkDate is a string in a date format

                                // ✅ Handle WorkDate properly
                                DateTime workDate;
                                if (model.WorkDate is DateTime dt) // if it's DateTime? property
                                    workDate = dt;
                                else
                                    workDate = DateTime.Parse(model.WorkDate.ToString()); // fallback if string

                                insertCmd.Parameters.Add("workdate", OracleDbType.Date).Value = workDate;
                                insertCmd.Parameters.Add("delay_reason", OracleDbType.Varchar2).Value = model.TaskTitle ?? "";
                                insertCmd.Parameters.Add("taskdescription", OracleDbType.Varchar2).Value = model.TaskDescription ?? "";

                                // ✅ Build Start and End DateTimes
                                DateTime startDateTime = workDate.Date.Add(TimeSpan.Parse(model.StartTime ?? "00:00"));
                                DateTime endDateTime = workDate.Date.Add(TimeSpan.Parse(model.EndTime ?? "00:00"));

                                insertCmd.Parameters.Add("starttime", OracleDbType.Date).Value = startDateTime;
                                insertCmd.Parameters.Add("endtime", OracleDbType.Date).Value = endDateTime;

                                insertCmd.Parameters.Add("status", OracleDbType.Varchar2).Value = model.Status ?? "";
                                insertCmd.Parameters.Add("emp_id", OracleDbType.Int32).Value = developerId;

                                insertCmd.ExecuteNonQuery();
                            }

                            trans.Commit();

                            return Json(new { status = "success" });
                        }
                        catch (Exception ex)
                        {
                            trans.Rollback();
                            return Json(new { status = "error", message = ex.Message });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Ideally log the exception here for debugging
                return Content("error");
            }
        }
        [HttpPost]
        public JsonResult DeleteDailyWork(int workId)
        {
            try
            {
                MaafinDBHelper mdh = new MaafinDBHelper();
                mdh.Connection();

                using (OracleConnection con = new OracleConnection(mdh.conStr1))
                {
                    con.Open();

                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        cmd.CommandText = @"
                    DELETE FROM MAAF_INT_CRF_DEVDAILYWORK
                    WHERE DAILY_ID = :workId";

                        cmd.Parameters.Add(new OracleParameter("workId", workId));

                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { status = "success" });
            }
            catch (Exception ex)
            {
                return Json(new { status = "error", message = ex.Message });
            }
        }

        public ActionResult UATForm()
        {
            return View();
        }

        public ActionResult WorkDateRequested_Status()
        {
            return View();
        }


    }
}