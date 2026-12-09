const fs=require('fs');const a=require(process.env.ADHAN_REFERENCE_PATH || 'adhan');
const methods=[['egyptian','Egyptian',30.0444,31.2357,'Africa/Cairo'],['egyptian','Egyptian',31.2001,29.9187,'Africa/Cairo'],['umm-al-qura','UmmAlQura',21.4225,39.8262,'Asia/Riyadh'],['mwl','MuslimWorldLeague',51.5074,-0.1278,'Europe/London'],['karachi','Karachi',24.8607,67.0011,'Asia/Karachi'],['dubai','Dubai',25.2048,55.2708,'Asia/Dubai'],['kuwait','Kuwait',29.3759,47.9774,'Asia/Kuwait'],['qatar','Qatar',25.2854,51.531,'Asia/Qatar'],['isna','NorthAmerica',40.7128,-74.006,'America/New_York'],['singapore','Singapore',1.3521,103.8198,'Asia/Singapore'],['moonsighting','MoonsightingCommittee',51.5074,-0.1278,'Europe/London'],['turkey','Turkey',41.0082,28.9784,'Europe/Istanbul']];
const rows=[];
for(const [id,method,lat,lon,zone] of methods)for(let month=0;month<12;month++)for(const hanafi of [false,true]) {
 const date=new Date(2026,month,15);const p=a.CalculationMethod[method]();
 if(id==='egyptian')p.methodAdjustments.dhuhr=0;
 // Match the existing C# provider's rounding; assert no silent change for existing users.
 if(id==='singapore')p.rounding='nearest';
 if(hanafi)p.madhab=a.Madhab.Hanafi;
 const t=new a.PrayerTimes(new a.Coordinates(lat,lon),date,p);
 rows.push({id,lat,lon,zone,date:`2026-${String(month+1).padStart(2,'0')}-15`,hanafi,utc:['fajr','sunrise','dhuhr','asr','maghrib','isha'].map(k=>t[k].toISOString())});
}
for(const [id,fajr,isha,lat,lon,zone] of [['france',12,12,48.8566,2.3522,'Europe/Paris'],['russia',16,15,55.7558,37.6173,'Europe/Moscow']])for(let month=0;month<12;month++) {
 const p=new a.CalculationParameters('Other',fajr,isha);const t=new a.PrayerTimes(new a.Coordinates(lat,lon),new Date(2026,month,15),p);
 rows.push({id,lat,lon,zone,date:`2026-${String(month+1).padStart(2,'0')}-15`,hanafi:false,utc:['fajr','sunrise','dhuhr','asr','maghrib','isha'].map(k=>t[k].toISOString())});
}
fs.writeFileSync(require('path').join(__dirname,'Fixtures','international-reference.json'),JSON.stringify(rows,null,2));console.log(rows.length+' reference days generated');

