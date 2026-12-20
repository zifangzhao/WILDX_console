// Optional artwork build only. The app and NSIS consume the checked-in resources.
const fs = require('node:fs')
const path = require('node:path')
const sharp = require('sharp')
const base = path.resolve(process.argv[2] || __dirname) + path.sep
const read = name => fs.readFileSync(path.join(__dirname, name))
const small = read('Waveform-small.svg'), tiny = read('Waveform-tiny.svg')
const sizeList=[16,20,24,32,40,48,64,96,128,256]
const render=(src,n)=>sharp(src,{density:144}).resize({width:n,kernel:'lanczos3'})
function dib(data,n){
  const stride=Math.ceil(n/32)*4, len=4*n*n
  const b=Buffer.alloc(40+len+stride*n)
  b.writeUInt32LE(40,0);b.writeInt32LE(n,4);b.writeInt32LE(2*n,8)
  b.writeUInt16LE(1,12);b.writeUInt16LE(32,14);b.writeUInt32LE(len+stride*n,20)
  for(let row=0;row<n;row++)for(let col=0;col<n;col++){
    const i=4*((n-1-row)*n+col),d=40+4*(row*n+col)
    b[d]=data[i+2];b[d+1]=data[i+1];b[d+2]=data[i];b[d+3]=data[i+3]
    if(!b[d+3])b[40+len+stride*row+(col>>3)]|=0x80>>(col%8)
  }
  return b
}
async function icon(src){
 const blocks=await Promise.all(sizeList.map(async n=>{
   const pixels=render(n<=20?tiny:n<=40?small:src,n).ensureAlpha()
   return n===256?pixels.png().toBuffer():dib(await pixels.raw().toBuffer(),n)
 }))
 const directory=Buffer.alloc(6+16*blocks.length)
 directory.writeUInt16LE(1,2);directory.writeUInt16LE(blocks.length,4)
 let at=directory.length
 blocks.forEach((b,i)=>{const k=6+16*i
   directory[k]=directory[k+1]=sizeList[i]%256
   directory.writeUInt16LE(1,k+4);directory.writeUInt16LE(32,k+6)
   directory.writeUInt32LE(b.length,k+8);directory.writeUInt32LE(at,k+12)
   at+=b.length
 })
 await fs.promises.writeFile(base+'Waveform.ico',Buffer.concat([directory,...blocks]))
 console.log('Windows icon',sizeList,at)
}

// NSIS Modern UI needs bottom-up, padded 24-bit Windows bitmaps.
async function panel(file, width, height, background, logo, size, x, y) {
  const mark = read(logo).toString().replace('width="1024" height="1024"',
    'x="'+x+'" y="'+y+'" width="'+size+'" height="'+size+'"')
  const svg = '<svg xmlns="http://www.w3.org/2000/svg" width="'+width+'" height="'+height+'">'+
    '<rect width="100%" height="100%" fill="'+background+'"/>'+mark+'</svg>'
  const rgb = await sharp(Buffer.from(svg), {density: 288}).resize(width,height).removeAlpha().raw().toBuffer()
  const stride = (width*3 + 3) & ~3
  const bmp = Buffer.alloc(54 + stride*height)
  bmp.write('BM')
  bmp.writeUInt32LE(bmp.length,2)
  bmp.writeUInt32LE(54,10)
  bmp.writeUInt32LE(40,14)
  bmp.writeUInt32LE(width,18)
  bmp.writeUInt32LE(height,22)
  bmp.writeUInt16LE(1,26)
  bmp.writeUInt16LE(24,28)
  bmp.writeUInt32LE(stride*height,34)
  for(let row=0; row<height; row++) for(let col=0; col<width; col++){
    const i = 3*((height-1-row)*width+col), d = 54+stride*row+col*3
    bmp[d]=rgb[i+2]; bmp[d+1]=rgb[i+1]; bmp[d+2]=rgb[i]
  }
  await fs.promises.writeFile(base+file,bmp)
}
fs.mkdirSync(base,{recursive:true})
Promise.all([
  icon(read('Waveform.svg')),
  render(read('Logo-reverse.svg'),128).png().toFile(base+'Logo-reverse.png'),
  panel('installerHeader.bmp',150,57,'#FFFFFF','Logo.svg',52,84,2.5),
  panel('installerFinish.bmp',164,314,'#082747','Logo-reverse.svg',116,24,99)
]).catch(error => { console.error(error); process.exitCode=1 })
