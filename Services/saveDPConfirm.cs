using Amino_Post_GR_DP_LiveSales;
using Amino_Post_GR_DP_LiveSales.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MySqlConnector;
using Newtonsoft.Json;
using Serilog;
using System;
using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text;
using static Amino_Post_GR_DP_LiveSales.Models.APIResponse;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Amino_Post_GR_DP_LiveSales.Services
{
    public class saveDPConfirm
    {
        private readonly IConfiguration _config;
        private readonly string _dbConnectionString;
        private readonly HttpClient _httpClient;
        private readonly AppDBContext _dbContext;
        private readonly MySqlConnection _bosConnection;

        public saveDPConfirm(IConfiguration config, AppDBContext dbContext)
        {
            _config = config;
            _dbConnectionString = _config["AppSettings:ConnectionString"]
               ?? throw new InvalidOperationException("DefaultConnection string is missing.");
            _httpClient = new HttpClient();
            _dbContext = dbContext;
            _bosConnection = new MySqlConnection(_config["AppSettings:BOSQAConnectionString"]);
        }

        public async Task<bool> SaveDPConfirm<TEntity>(string wano) where TEntity : class
        {
            try
            {
                var isValid = true;
                var results = await _dbContext.Set<TEntity>()
                .Where(p =>
                    EF.Property<string>(p, "WANO") == wano &&
                    EF.Property<bool>(p, "ISGRCREATED") &&
                    EF.Property<bool>(p, "ISGRPOSTED") &&
                    !EF.Property<bool>(p, "ISDPCONFIRM") &&
                    !EF.Property<bool>(p, "ISERROR") &&
                    !string.IsNullOrEmpty(EF.Property<string>(p, "GRDOCNO")))
                .Select(g => new
                {
                    type = EF.Property<string>(g, "STSTYPE"),
                    reftype = EF.Property<string>(g, "TRTYPE"),
                    refno = EF.Property<string>(g, "WANO"),
                    confirmdate = EF.Property<DateTime?>(g, "DOCDATE") ?? null,
                    plateno = EF.Property<string>(g, "PLATENO"),
                    docno = EF.Property<string>(g, "AMINOREFNO"),
                    itemcode = EF.Property<string>(g, "ITEMCODE"),
                    hauldate = EF.Property<DateTime?>(g, "HAULDATE") ?? null,
                    farmhd = EF.Property<double>(g, "FARMHDS"),
                    farmkg = EF.Property<double>(g, "FARMKGS"),
                    unitprice = EF.Property<double>(g, "ITEMCOST"),
                    farmcode = EF.Property<string>(g, "FROMMAINWHSCODE"),
                    houseno = EF.Property<string>(g, "FROMWHSCODE"),
                    projcode = EF.Property<string>(g, "IO"),
                    plantcode = EF.Property<string>(g, "TOWHSCODE"),
                    planthd = EF.Property<double>(g, "PLANTHDS"),
                    plantkg = EF.Property<double>(g, "PLANTKGS"),
                    doahd = EF.Property<double>(g, "DOAHDS"),
                    doakg = EF.Property<double>(g, "DOAKGS"),
                    daahd = EF.Property<double>(g, "DAAHDS"),
                    daakg = EF.Property<double>(g, "DAAKGS"),
                    unhanghd = EF.Property<double>(g, "UBHDS"),
                    unhangkg = EF.Property<double>(g, "UBKGS"),
                    smallhd = EF.Property<double>(g, "SBHDS"),
                    smallkg = EF.Property<double>(g, "SBKGS"),
                    sehd = EF.Property<double>(g, "SEHDS"),
                    sekg = EF.Property<double>(g, "SEKGS"),
                    coop = EF.Property<double>(g, "COOPS"),
                    uniformity = EF.Property<double>(g, "UNIFORMITY"),
                    forecast = EF.Property<double>(g, "FORECAST")
                })  
                .ToListAsync();

                var jsonString = new jsonModelDPConfirm();
                string tempDocno = "";
                foreach (var item in results)
                {

                    if (tempDocno != item.refno)
                    {
                        tempDocno = item.refno;
                        jsonString = new jsonModelDPConfirm
                        {
                            company = _config["Authorization:Company"],
                            branch = _config["Authorization:Branch"],
                            userid = _config["Authorization:UserId"],
                            jwt = _config["Authorization:JWT"],
                            type = item.type,
                            reftype = item.reftype,
                            refno = item.refno,
                            confirmdate = item.confirmdate,
                            plateno = item.plateno,
                            details = new List<DPConfirmDetails>()
                            //isValid = await CreateSendPayload(item.refno)
                        };
                    }

                    jsonString.details.Add(new DPConfirmDetails
                    {
                        docno = item.docno,
                        itemcode = item.itemcode,
                        hauldate = item.hauldate,
                        farmhd = item.farmhd,
                        farmkg = item.farmkg,
                        unitprice = item.unitprice,
                        farmcode = item.farmcode,
                        houseno = item.houseno,
                        projcode = item.projcode,
                        plantcode = item.plantcode,
                        planthd = item.planthd,
                        plantkg = item.plantkg,
                        doahd = item.doahd,
                        doakg = item.doakg,
                        daahd = item.daahd,
                        daakg = item.daakg,
                        unhanghd = item.unhanghd,
                        unhangkg = item.unhangkg,
                        smallhd = item.smallhd,
                        smallkg = item.smallkg,
                        sehd = item.sehd,
                        sekg = item.sekg,
                        coop = item.coop,
                        uniformity = item.uniformity,
                        forecast = item.forecast
                    });

                }
                // check payload
                Log.Information("Payload: " + JsonConvert.SerializeObject(jsonString, Formatting.Indented));
                // check URL
                Log.Information("URL: " + _config["API:BaseUrlDPConfirmQA"]);


                var response = await _httpClient.PostAsJsonAsync(_config["API:BaseUrlDPConfirmQA"], jsonString);
                if (response.IsSuccessStatusCode)
                {
                    var StringContent = await response.Content.ReadAsStringAsync();
                    apiResponse? result = JsonConvert.DeserializeObject<apiResponse>(StringContent);

                    if (result != null && result.ResultCode)
                    {
                        foreach (var item in result.confirmNo)
                        {
                            var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.WANO == wano)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.ISDPCONFIRM, true)
                                .SetProperty(b => b.DPCONFIRMNO, item.dpConfirmDocno)
                            );
                            isValid = true;

                        }
                        //    isValid = tr
                    }
                    else
                    {
                        Log.Error($"Result Data - DocNo: {jsonString.refno}, ResultCode: {result.ResultCode}, ResultMessage: {result.ResultMessage}");
                        var success = _dbContext.BOSDP_LiveSales
                            .Where(x => x.WANO == jsonString.refno)
                            .ExecuteUpdate(setters => setters
                                .SetProperty(b => b.ISERROR, true)
                                .SetProperty(b => b.ISSENT, true)
                                .SetProperty(b => b.ERRORMESSAGE, JsonConvert.SerializeObject(result.Errors))
                            );
                        isValid = false;
                    }
                }
                else
                {
                    Log.Error($"Failed to send payload for refno {jsonString.refno}. Status code: {response.StatusCode}");
                    isValid = false;
                }

                return isValid;
            }
            catch (Exception ex)
            {
                Log.Error($"Error in SaveDPConfirm: {ex.Message}");
                return false;
            }
        }
    }
}
