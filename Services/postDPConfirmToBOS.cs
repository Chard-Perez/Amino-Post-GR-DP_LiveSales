using Amino_Post_GR_DP_LiveSales;
using Amino_Post_GR_DP_LiveSales.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using Serilog;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using static Dapper.SqlMapper;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Amino_Post_GR_DP_LiveSales.Services
{
    internal class postDPConfirmToBOS
    {
        private readonly IConfiguration _config;
        private readonly string _dbConnectionString;
        private readonly HttpClient _httpClient;
        private readonly AppDBContext _dbContext;
        private readonly MySqlConnection _bosConnection;
        private readonly saveAsDraftGRDPConfirm _saveAsDraftGRDPConfirm;
        private readonly postGRDPConfirm _postGRDPConfirm;
        private readonly saveDPConfirm _saveDPConfirm;
        public postDPConfirmToBOS(IConfiguration config, AppDBContext dbContext)
        {
            _config = config;
            _dbConnectionString = _config["AppSettings:ConnectionString"]
               ?? throw new InvalidOperationException("DefaultConnection string is missing.");
            _httpClient = new HttpClient();
            _dbContext = dbContext;
            _bosConnection = new MySqlConnection(_config["AppSettings:BOSQAConnectionString"]);
            _saveAsDraftGRDPConfirm = new saveAsDraftGRDPConfirm(dbContext, _config);
            _postGRDPConfirm = new postGRDPConfirm(_config, _dbContext);
            _saveDPConfirm = new saveDPConfirm(_config, _dbContext);
        }

        public async Task postDPConfirm()
        {
            try
            {

                Log.Information($"Post DP Confirm Started:");
                 
                Log.Information($"GR Draft");
                var connStr = _dbContext.Database.GetDbConnection().ConnectionString;

                List<string> stsDocno = new List<string>();
                bool success = true;
                var results = await _dbContext.Set<BOSDP_LiveSales>()
                .Where(p =>
                    (
                        !EF.Property<bool>(p, "ISGRCREATED") &&
                        !EF.Property<bool>(p, "ISERROR") &&
                        !EF.Property<bool>(p, "ISSENT") &&
                        !EF.Property<bool>(p, "ISCANCELLED") &&
                        !EF.Property<bool>(p, "ISGRPOSTED") &&
                        !EF.Property<bool>(p, "ISDPCONFIRM")  &&
                        string.IsNullOrEmpty(EF.Property<string>(p, "GRDOCNO")) &&
                        string.IsNullOrEmpty(EF.Property<string>(p, "DPCONFIRMNO")) ||
                        (
                            EF.Property<bool>(p, "ISRERUN") &&
                            !EF.Property<bool>(p, "ISCANCELLED") &&
                            (
                                !EF.Property<bool>(p, "ISDPCONFIRM") ||
                                !EF.Property<bool>(p, "ISGRPOSTED") ||
                                !EF.Property<bool>(p, "ISGRPOSTED")
                            )
                         )
                    )
                    )
                .GroupBy(p => EF.Property<string>(p, "WANO"))
                .Select(g => new
                {
                    refno = g.Key,
                    itemCount = g.Count(),
                    issent = EF.Property<bool>(g.First(), "ISSENT"),
                    isgrcreated = EF.Property<bool>(g.First(), "ISGRCREATED"),
                    isgrposted = EF.Property<bool>(g.First(), "ISGRPOSTED"),
                    isdpconfirm = EF.Property<bool>(g.First(), "ISDPCONFIRM"),
                    //gidocno = EF.Property<string>(g.First(), "GIDOCNO"),
                    //reftype = EF.Property<string?>(g.First(), "REFTYPE") ?? string.Empty
                })
                .ToListAsync();
                Log.Information($"Total records to process: {results.Count}");
                foreach (var item in results)
                {
                    Log.Information($"Processing item with ID: {item.refno}");
                    if (passedValidationsDP(item.refno))
                    {
                        Console.WriteLine($"IsGRCREATED {item.isgrcreated}, ISGRPOSTED {item.isgrposted}, ISDPCONFIRM{item.isdpconfirm}");
                        if(!item.isgrcreated && success)
                        {
                            success = await _saveAsDraftGRDPConfirm.SaveAsDraftGR(item.refno);
                            Log.Information($"SaveAsDraftGR result for {item.refno}: {success}");
                        }
                        if (!item.isgrposted && success)
                        {
                            success = await _postGRDPConfirm.postGRAPI<BOSDP_LiveSales>(item.refno);
                            Log.Information($"postGRAPI result for {item.refno}: {success}");
                        }
                        if (!item.isdpconfirm && success)
                        {
                            success = await _saveDPConfirm.SaveDPConfirm<BOSDP_LiveSales>(item.refno);
                            Log.Information($"SaveDPConfirm result for {item.refno}: {success}");
                        }
                        Console.WriteLine($"Success? {success}");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Error in postDPConfirm: {ex.Message}");
                throw;
            }

        }



        //public Task<bool> GRValidation()
        //{

        //    return Task.FromResult(true);
        //}


        private bool passedValidationsDP(string refno)
        {
            try
            {
                string errorMessage = string.Empty;
                bool isValid = true;
                
                var connStr = _dbContext.Database.GetDbConnection().ConnectionString;
                var results = _dbContext.BOSDP_LiveSales
                    .Where(p => (p.WANO == refno && p.ISSENT == false && p.ISERROR == false && p.ISPOSTEDCSV == false && p.ISCANCELLED == false && p.ISGRCREATED == false && p.ISGRPOSTED == false && p.ISDPCONFIRM == false || (p.WANO == refno && p.ISRERUN == true && p.ISCANCELLED == false && (p.ISDPCONFIRM == false || p.ISGRPOSTED == false || p.ISGRPOSTED == false)))
                    )
                    .ToList();

                _bosConnection.Open();
                Log.Information($"Validating records for refno: {refno}, {results}");
                foreach (var item in results)
                {
                    Console.WriteLine(item.ID);
                    if (item.DOCDATE == null)
                    {
                        errorMessage += $"DOCDATE is required for docno {item.WANO}. ";
                        isValid = false;
                    }
                    if (item.TAXDATE == null)
                    {
                        errorMessage += $"TAXDATE is required for docno {item.WANO}. ";
                        isValid = false;
                    }
                    if (item.DOCDUEDATE == null)
                    {
                        errorMessage += $"DOCDUEDATE is required for docno {item.WANO}. ";
                        isValid = false;
                    }

                    if (!string.IsNullOrEmpty(item.AMINOFROMWHSCODE))
                    {
                        Console.WriteLine($"Executing query: {item.AMINOFROMWHSCODE}");
                        string query = $"SELECT warehouse, u_mo_whs, u_profitcenter FROM warehouses WHERE u_aminowarehouse = '{item.AMINOFROMWHSCODE}' ";
                        using MySqlConnector.MySqlCommand command = new MySqlConnector.MySqlCommand(query, _bosConnection);

                        using MySqlConnector.MySqlDataReader reader = command.ExecuteReader();
                        string u_aminowarehouse = string.Empty;
                        string u_mo_whs = string.Empty;
                        string u_profitcenter = string.Empty;
                        while (reader.Read())
                        {
                            u_aminowarehouse = reader.GetString("warehouse");
                            u_mo_whs = reader.GetString("u_mo_whs");
                            u_profitcenter = reader.GetString("u_profitcenter");
                        }

                        if (string.IsNullOrEmpty(u_aminowarehouse))
                        {
                            errorMessage += $"Aminofromwhscode is not mapped for docno {item.AMINOREFNO}. BOSCode: {item.AMINOFROMWHSCODE} ";
                            isValid = false;
                        }
                        else
                        {
                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.ID == item.ID)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.FROMWHSCODE, u_aminowarehouse)
                                .SetProperty(b => b.FROMPROFITCENTER, u_profitcenter)
                            );

                        }
                        if (item.STSTYPE == "IBG")
                        {
                            if (string.IsNullOrEmpty(u_mo_whs))
                            {
                                errorMessage += $"u_mo_whs is not mapped for docno {item.AMINOREFNO}. BOSCode: {item.AMINOFROMWHSCODE} ";
                                isValid = false;
                            }
                            else
                            {
                                var success = _dbContext.BOSDP_LiveSales
                                .Where(x => x.ID == item.ID)
                                .ExecuteUpdate(setters => setters
                                    .SetProperty(b => b.FROMMAINWHSCODE, u_mo_whs)
                                );
                            }
                        }
                        else if (item.STSTYPE == "CG")
                        {

                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.ID == item.ID)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.FROMMAINWHSCODE, u_aminowarehouse)
                            );

                        }
                    }
                    else
                    {
                        errorMessage += $"Aminofromwhscode is not mapped for docno {item.AMINOREFNO}. BOSCode: {item.AMINOFROMWHSCODE} ";
                        isValid = false;
                    }

                    if (!string.IsNullOrEmpty(item.AMINOTOWHSCODE))
                    {
                        Console.WriteLine($"Executing query: {item.AMINOTOWHSCODE}");
                        string query = $"SELECT warehouse, u_profitcenter FROM warehouses WHERE u_aminowarehouse = '{item.AMINOTOWHSCODE}' ";
                        using MySqlConnector.MySqlCommand command = new MySqlConnector.MySqlCommand(query, _bosConnection);

                        using MySqlConnector.MySqlDataReader reader = command.ExecuteReader();
                        string u_aminowarehouse = string.Empty;
                        string u_profitcenter = string.Empty;
                        while (reader.Read())
                        {
                            u_aminowarehouse = reader.GetString("warehouse");
                            u_profitcenter = reader.GetString("u_profitcenter");
                        }

                        if (string.IsNullOrEmpty(u_aminowarehouse))
                        {
                            errorMessage += $"Aminotowhscode is not mapped for docno {item.AMINOREFNO}. BOSCode: {item.AMINOTOWHSCODE} ";
                            isValid = false;
                        }
                        else
                        {
                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.ID == item.ID)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.TOWHSCODE, u_aminowarehouse)
                                .SetProperty(b => b.TOPROFITCENTER, u_profitcenter)
                            );

                        }

                    }
                    else
                    {
                        errorMessage += $"Aminotowhscode is not mapped for docno {item.AMINOREFNO}. BOSCode: {item.AMINOTOWHSCODE} ";
                        isValid = false;
                    }
                    if (!string.IsNullOrEmpty(item.AMINOIO))
                    {
                        Console.WriteLine($"Executing query: {item.AMINOIO}");
                        string query = $"SELECT projcode FROM projects WHERE projcode = '{item.AMINOIO}' ";
                        using MySqlConnector.MySqlCommand command = new MySqlConnector.MySqlCommand(query, _bosConnection);

                        using MySqlConnector.MySqlDataReader reader = command.ExecuteReader();
                        string u_aminoio = string.Empty;
                        while (reader.Read())
                        {
                            u_aminoio = reader.GetString("projcode");
                        }

                        if (string.IsNullOrEmpty(u_aminoio))
                        {
                            errorMessage += $"AminoIO is missing in BOS for docno {item.AMINOREFNO}. BOSCode: {item.AMINOIO} ";
                            isValid = false;
                        }
                        else
                        {
                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.ID == item.ID)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.IO, u_aminoio)
                            );

                        }

                    }
                    else
                    {
                        errorMessage += $"AminoIO is null for docno {item.AMINOREFNO}.";
                        isValid = false;
                    }

                    if (!string.IsNullOrEmpty(item.AMINOITEMCODE))
                    {
                        Console.WriteLine($"Executing query: {item.AMINOITEMCODE}");
                        string query = $"SELECT itemcode FROM items WHERE itemcode = '{item.AMINOITEMCODE}' ";
                        using MySqlConnector.MySqlCommand command = new MySqlConnector.MySqlCommand(query, _bosConnection);

                        using MySqlConnector.MySqlDataReader reader = command.ExecuteReader();
                        string itemcode = string.Empty;
                        while (reader.Read())
                        {
                            itemcode = reader.GetString("itemcode");
                        }

                        if (string.IsNullOrEmpty(itemcode))
                        {
                            errorMessage += $"AminoItemcode is missing in BOS for docno {item.AMINOREFNO}. BOSCode: {item.AMINOITEMCODE} ";
                            isValid = false;
                        }
                        else
                        {
                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.ID == item.ID)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.ITEMCODE, itemcode)
                            );

                        }

                    }
                    else
                    {
                        errorMessage += $"AminoItemcode is null for docno {item.AMINOREFNO}.";
                        isValid = false;
                    }

                    if (string.IsNullOrEmpty(item.TRTYPE))
                    {
                        errorMessage += $"TRTYPE is null for docno {item.AMINOREFNO}.";
                        isValid = false;
                    }

                    if (string.IsNullOrEmpty(item.PLATENO))
                    {
                        errorMessage += $"PLATENO is null for docno {item.AMINOREFNO}.";
                        isValid = false;
                    }

                    if (item.HAULDATE == null)
                    {
                        errorMessage += $"HAULDATE is null for docno {item.AMINOREFNO}.";
                        isValid = false;
                    }

                    var recordValues = GetRecordValues(item);
                    foreach (var kvp in recordValues)
                    {
                        if (!checkNegativeValues(kvp.Value))
                        {
                            errorMessage += $"{kvp.Key} has a negative value for docno {item.WANO}. ";
                            isValid = false;
                        }
                    }

                    if (item.ITEMCOST <= 0)
                    {
                        var confirmdate = item.DOCDATE?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); ;
                        Console.WriteLine($"Executing query: {item.ITEMCOST}");
                        string query = $"select u_cost from u_standardcost_weekly where '{confirmdate}' between u_datefrom and u_dateto and company = 'BPI' and branch = 'HO' and u_itemcode = '{item.ITEMCODE}' and  u_warehouse='{item.FROMMAINWHSCODE}'";
                        Console.WriteLine($"Query: {query}");
                        using MySqlConnector.MySqlCommand command = new MySqlConnector.MySqlCommand(query, _bosConnection);

                        using MySqlConnector.MySqlDataReader reader = command.ExecuteReader();
                        double Cost = 0;
                        while (reader.Read())
                        {
                            Cost = reader.GetDouble("u_cost");
                        }

                        if (Cost == 0)
                        {
                            errorMessage += $"No cost maintained for Itemcode: [ {item.AMINOITEMCODE} ] and Warehouse: [ {item.FROMMAINWHSCODE} ] ";
                            isValid = false;
                        }
                        else
                        {
                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.ID == item.ID)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.ITEMCOST, Cost)
                                .SetProperty(b => b.UNITPRICE, Cost)
                            );

                        }

                    }

                }

                if(!isValid)
                {
                    Log.Error($"Validation failed for refno {refno}: {errorMessage}");
                    var success = _dbContext.BOSDP_LiveSales
                        .Where(x => x.WANO == refno)
                        .ExecuteUpdate(setters => setters
                            .SetProperty(b => b.ISERROR, true)
                            .SetProperty(b => b.ISSENT, true)
                            .SetProperty(b => b.ERRORMESSAGE, errorMessage)
                        );
                }

                _bosConnection.Close();
                return isValid;
            }
            catch (Exception ex)
            {
                Log.Error($"Error in passedValidationsDP for refno {refno}: {ex.Message}");
                return false;
            }


        }

        private bool checkNegativeValues( double qty)
        {
            if (qty < 0)
            {
                return false;
            }
            return true;
        }

        private Dictionary<string, double> GetRecordValues(BOSDP_LiveSales record)
        {
            return new Dictionary<string, double>
            {
                { nameof(record.FARMHDS), record.FARMHDS },
                { nameof(record.FARMKGS), record.FARMKGS },
                { nameof(record.PLANTHDS), record.PLANTHDS },
                { nameof(record.PLANTKGS), record.PLANTKGS },
                { nameof(record.DOAHDS), record.DOAHDS },
                { nameof(record.DOAKGS), record.DOAKGS },
                { nameof(record.DAAKGS), record.DAAKGS },
                { nameof(record.DAAHDS), record.DAAHDS },
                { nameof(record.UBHDS), record.UBHDS },
                { nameof(record.UBKGS), record.UBKGS },
                { nameof(record.SBHDS), record.SBHDS },
                { nameof(record.SBKGS), record.SBKGS },
                { nameof(record.SEHDS), record.SEHDS },
                { nameof(record.SEKGS), record.SEKGS },
                { nameof(record.COOPS), record.COOPS },
                { nameof(record.UNIFORMITY), record.UNIFORMITY },
                { nameof(record.FORECAST), record.FORECAST },
            };
        }
    }
}
