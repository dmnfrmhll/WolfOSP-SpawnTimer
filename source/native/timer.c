// WolfOSP Vulkan 1.2 explicit layer. One game instance, graphics/present queue and swapchain.
#define VK_NO_PROTOTYPES
#include "vk_layer.h"
typedef unsigned U;
#define WIN __stdcall
#define IMP __declspec(dllimport)
IMP void* WIN OpenFileMappingA(U,int,const char*);
IMP void* WIN MapViewOfFile(void*,U,U,U,U);
IMP int WIN CloseHandle(void*);
IMP int WIN UnmapViewOfFile(void*);
IMP U WIN GetTickCount(void);
IMP U WIN GetCurrentProcessId(void);
int _fltused=0;
void *memset(void*p,int x,unsigned n){volatile char*b=p;while(n--)*b++=x;return p;}
void *memcpy(void*p,const void*q,unsigned n){volatile char*b=p;const char*s=q;while(n--)*b++=*s++;return p;}
static int eq(const char*a,const char*b){while(*a&&*a==*b){a++;b++;}return *a==*b;}
static volatile U *data;
static void *mapping;
static void connect(void){
 if(data)return;
 mapping=OpenFileMappingA(6,0,"Local\\RTCW_SpawnHUD_v6");
 if(mapping){
  data=MapViewOfFile(mapping,6,0,0,64);
  if(!data){CloseHandle(mapping);mapping=0;}
 }
}
static PFN_vkGetInstanceProcAddr gi;
static PFN_vkGetDeviceProcAddr gd;
static PFN_vkDestroyInstance fDestroyInstance;
static PFN_vkGetPhysicalDeviceMemoryProperties fProps;
static VkInstance inst;
static VkDevice dev;
#define API(X) X(CreateBuffer) X(GetBufferMemoryRequirements) X(AllocateMemory) X(BindBufferMemory) X(DestroyBuffer) X(FreeMemory) X(CmdUpdateBuffer) X(CmdCopyBufferToImage) X(CmdPipelineBarrier) X(QueuePresentKHR) X(DestroyDevice) X(CreateSwapchainKHR) X(GetSwapchainImagesKHR) X(DeviceWaitIdle)
#define DECL(x) static PFN_vk##x f##x;
API(DECL)
static struct {VkExtent2D size;VkImage images[16];U n,rgba;}ctx;
static VkBuffer buffer;
static VkDeviceMemory memory;
#define CAPACITY (348*57*4)
static void initBuffer(VkPhysicalDevice pd){
 VkBufferCreateInfo bc={.sType=VK_STRUCTURE_TYPE_BUFFER_CREATE_INFO,.size=CAPACITY,.usage=VK_BUFFER_USAGE_TRANSFER_SRC_BIT|VK_BUFFER_USAGE_TRANSFER_DST_BIT};
 VkBuffer tmp=0;
 if(fCreateBuffer(dev,&bc,0,&tmp))return;
 VkMemoryRequirements req;fGetBufferMemoryRequirements(dev,tmp,&req);
 VkPhysicalDeviceMemoryProperties props;fProps(pd,&props);
 for(U i=0;i<props.memoryTypeCount;i++){
  if(!(req.memoryTypeBits&(1u<<i))||(props.memoryTypes[i].propertyFlags&(VK_MEMORY_PROPERTY_LAZILY_ALLOCATED_BIT|VK_MEMORY_PROPERTY_PROTECTED_BIT)))continue;
  VkMemoryAllocateInfo ai={VK_STRUCTURE_TYPE_MEMORY_ALLOCATE_INFO,0,req.size,i};
  if(fAllocateMemory(dev,&ai,0,&memory))continue;
  if(!fBindBufferMemory(dev,tmp,memory,0)){buffer=tmp;return;}
  fFreeMemory(dev,memory,0);memory=0;
 }
 fDestroyBuffer(dev,tmp,0);
}
static VkResult WIN makeSwap(VkDevice d,const VkSwapchainCreateInfoKHR*c,const VkAllocationCallbacks*a,VkSwapchainKHR*s){
 VkResult r=fCreateSwapchainKHR(d,c,a,s);
 if(!r){
  ctx.n=0;ctx.size=c->imageExtent;
  ctx.rgba=c->imageFormat==VK_FORMAT_R8G8B8A8_UNORM||c->imageFormat==VK_FORMAT_R8G8B8A8_SRGB;
  U n=16;
  if((ctx.rgba||c->imageFormat==VK_FORMAT_B8G8R8A8_UNORM||c->imageFormat==VK_FORMAT_B8G8R8A8_SRGB)&&(c->imageUsage&VK_IMAGE_USAGE_TRANSFER_DST_BIT)&&!fGetSwapchainImagesKHR(d,*s,&n,ctx.images))ctx.n=n;
  if(data){data[9]=3;data[14]=c->imageFormat;data[15]=ctx.n;}
 }
 return r;
}
static void WIN freeDevice(VkDevice d,const VkAllocationCallbacks*a){
 if(buffer){fDeviceWaitIdle(d);fDestroyBuffer(d,buffer,0);fFreeMemory(d,memory,0);}
 buffer=0;memory=0;dev=0;ctx.n=0;
 fDestroyDevice(d,a);
}
static void WIN freeInstance(VkInstance i,const VkAllocationCallbacks*a){
 if(data){data[9]=0;data[8]=0;UnmapViewOfFile((void*)data);CloseHandle(mapping);data=0;mapping=0;}
 fDestroyInstance(i,a);
}

#include "digits.h"
// Each run is a contiguous part of the text. Leave the game pixels in the gaps intact.
static U pixels[CAPACITY/4];
static VkBufferImageCopy runs[1100];
static void draw(VkCommandBuffer cmd,VkImage image){
 U layout=data[5];int w=(layout&1)?224:150,h=w==224?43:29;
 U packed=data[4],px=packed&65535,py=packed>>16;
 if(px>10000||py>10000||ctx.size.width<w||ctx.size.height<h)return;
 int dx=(ctx.size.width-w)*px/10000,dy=(ctx.size.height-h)*py/10000;
 U nr=0;
 U secs[2]={data[3],data[2]};
 int counts[2];
 for(int i=0;i<2;i++){if(secs[i]>999)secs[i]=0;counts[i]=secs[i]>=100?3:(secs[i]>=10||(i==1&&secs[i]==0))?2:1;}
 int origin=112-17*(counts[0]+counts[1])-8;
 for(int row=0;row<2;row++){
  if(layout&0x80000000u){
   U xPos=row?((layout>>1)&16383):px,yPos=row?((layout>>16)&16383):py;
   if(xPos>10000||yPos>10000)return;
   int center=origin+(row?34*counts[0]+16:0)+17*counts[row];
   dx=(int)(((ctx.size.width-w/2)*xPos+5000)/10000)-((center-56)*w/224);
   dy=(int)(((ctx.size.height-h)*yPos+5000)/10000);
  }
  U rgb=data[6+row];
  if(!(rgb>>24))rgb=row?0xff0000:0x007fff;
  rgb&=0xffffff;int firstRun=nr;
  U sec=secs[row];
  int n=counts[row];
  U color=rgb;
  if(ctx.rgba)color=((color&255)<<16)|(color&0xff00)|((color>>16)&255);
  color|=0xff000000;
  for(int j=0;j<n;j++){
   int d=sec%10;sec/=10;
   int left=origin+(row?34*counts[0]+16:0)+17+(n-1-j)*34-widths[d]/2;
   int minX=(left*w+223)/224, maxX=((left+widths[d])*w+223)/224;
   int minY=0,maxY=h;
   for(int y=minY;y<maxY;y++){
    unsigned long long mask=digits[d*43+y*43/h];int a=-1;
    for(int x=minX;x<=maxX;x++){
     if(x<maxX&&((mask>>(x*224/w-left))&1)){
      if(a<0)a=x;
      pixels[w*y+x]=color;
     }else if(a>=0){
      int merged=0;
      for(int q=(int)nr-1;q>=firstRun&&q>=(int)nr-6;q--){
       VkBufferImageCopy *prev=&runs[q];
       if(prev->imageOffset.x==dx+a&&prev->imageExtent.width==x-a&&prev->imageOffset.y+prev->imageExtent.height==dy+y){
        prev->imageExtent.height++;merged=1;break;
       }
      }
      if(!merged&&nr<1100)runs[nr++]=(VkBufferImageCopy){.bufferOffset=4*(w*y+a),.bufferRowLength=w,.imageSubresource={VK_IMAGE_ASPECT_COLOR_BIT,0,0,1},.imageOffset={dx+a,dy+y,0},.imageExtent={x-a,1,1}};
      a=-1;
     }
    }
   }
  }
 }
 // Serialize reuse of the small device-local HUD buffer on the game's transfer stream.
 VkMemoryBarrier mem={VK_STRUCTURE_TYPE_MEMORY_BARRIER,0,VK_ACCESS_TRANSFER_READ_BIT|VK_ACCESS_TRANSFER_WRITE_BIT,VK_ACCESS_TRANSFER_WRITE_BIT};
 fCmdPipelineBarrier(cmd,VK_PIPELINE_STAGE_TRANSFER_BIT,VK_PIPELINE_STAGE_TRANSFER_BIT,0,1,&mem,0,0,0,0);
 U bytes=w*h*4;
 for(U off=0;off<bytes;off+=32768)
  fCmdUpdateBuffer(cmd,buffer,off,bytes-off>32768?32768:bytes-off,pixels+off/4);
 mem.srcAccessMask=VK_ACCESS_TRANSFER_WRITE_BIT;mem.dstAccessMask=VK_ACCESS_TRANSFER_READ_BIT|VK_ACCESS_TRANSFER_WRITE_BIT;
 fCmdPipelineBarrier(cmd,VK_PIPELINE_STAGE_TRANSFER_BIT,VK_PIPELINE_STAGE_TRANSFER_BIT,0,1,&mem,0,0,0,0);
 if(nr)fCmdCopyBufferToImage(cmd,buffer,image,VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL,nr,runs);
 data[12]=ctx.size.width;data[13]=ctx.size.height;
 data[9]=4;data[11]=GetCurrentProcessId();data[8]=GetTickCount();
}
static void WIN barrier(VkCommandBuffer cmd,VkPipelineStageFlags src,VkPipelineStageFlags dst,VkDependencyFlags flags,U n,const VkMemoryBarrier*m,U b,const VkBufferMemoryBarrier*buf,U k,const VkImageMemoryBarrier*im){
 if(buffer&&data&&data[1]&&GetTickCount()-data[0]<1500)
 for(U i=0;i<k;i++)if(im[i].newLayout==VK_IMAGE_LAYOUT_PRESENT_SRC_KHR&&im[i].oldLayout==VK_IMAGE_LAYOUT_TRANSFER_DST_OPTIMAL)
  for(U j=0;j<ctx.n;j++)if(ctx.images[j]==im[i].image){draw(cmd,im[i].image);break;}
 fCmdPipelineBarrier(cmd,src,dst,flags,n,m,b,buf,k,im);
}
static VkResult WIN present(VkQueue q,const VkPresentInfoKHR*p){
 VkResult r=fQueuePresentKHR(q,p);
 if(data&&r==0&&data[9]==4)data[10]++;
 return r;
}

static VkResult WIN createInstance(const VkInstanceCreateInfo*c,const VkAllocationCallbacks*a,VkInstance*out){
 connect();if(data)data[9]=101;
 VkLayerInstanceCreateInfo*l=(void*)c->pNext;
 while(l&&(l->sType!=VK_STRUCTURE_TYPE_LOADER_INSTANCE_CREATE_INFO||l->function!=VK_LAYER_LINK_INFO))l=(void*)l->pNext;
 if(!l)return VK_ERROR_INITIALIZATION_FAILED;
 gi=l->u.pLayerInfo->pfnNextGetInstanceProcAddr;
 l->u.pLayerInfo=l->u.pLayerInfo->pNext;
 VkResult r=((PFN_vkCreateInstance)gi(0,"vkCreateInstance"))(c,a,out);
 if(!r){inst=*out;fDestroyInstance=(PFN_vkDestroyInstance)gi(inst,"vkDestroyInstance");fProps=(PFN_vkGetPhysicalDeviceMemoryProperties)gi(inst,"vkGetPhysicalDeviceMemoryProperties");if(data)data[9]=1;}
 return r;
}
static VkResult WIN createDevice(VkPhysicalDevice pd,const VkDeviceCreateInfo*c,const VkAllocationCallbacks*a,VkDevice*out){
 if(data)data[9]=102;
 VkLayerDeviceCreateInfo*link=0;
 for(VkLayerDeviceCreateInfo*l=(void*)c->pNext;l;l=(void*)l->pNext){
  if(l->sType!=VK_STRUCTURE_TYPE_LOADER_DEVICE_CREATE_INFO)continue;
  if(l->function==VK_LAYER_LINK_INFO)link=l;
 }
 if(!link)return VK_ERROR_INITIALIZATION_FAILED;
 PFN_vkGetInstanceProcAddr next=link->u.pLayerInfo->pfnNextGetInstanceProcAddr;
 gd=link->u.pLayerInfo->pfnNextGetDeviceProcAddr;
 link->u.pLayerInfo=link->u.pLayerInfo->pNext;
 VkResult r=((PFN_vkCreateDevice)next(inst,"vkCreateDevice"))(pd,c,a,out);
 if(r)return r;
 dev=*out;
 #define GET(x) f##x=(PFN_vk##x)gd(dev,"vk"#x);
 API(GET)
 initBuffer(pd);
 if(data)data[9]=2;
 return r;
}
#define MATCH(n,f) if(eq(name,"vk"#n))return (PFN_vkVoidFunction)f
static PFN_vkVoidFunction WIN deviceAddr(VkDevice d,const char*name){
 MATCH(GetDeviceProcAddr,deviceAddr);
 MATCH(CreateSwapchainKHR,makeSwap);
 MATCH(CmdPipelineBarrier,barrier);
 MATCH(QueuePresentKHR,present);
 MATCH(DestroyDevice,freeDevice);
 return d&&gd?gd(d,name):0;
}
static PFN_vkVoidFunction WIN instanceAddr(VkInstance i,const char*name){
 MATCH(GetInstanceProcAddr,instanceAddr);
 MATCH(GetDeviceProcAddr,deviceAddr);
 MATCH(CreateInstance,createInstance);
 MATCH(DestroyInstance,freeInstance);
 MATCH(CreateDevice,createDevice);
 MATCH(CreateSwapchainKHR,makeSwap);
 MATCH(CmdPipelineBarrier,barrier);
 MATCH(QueuePresentKHR,present);
 MATCH(DestroyDevice,freeDevice);
 return i&&gi?gi(i,name):0;
}
VkResult WIN vkNegotiateLoaderLayerInterfaceVersion(VkNegotiateLayerInterface*p){
 connect();if(data)data[9]=100;
 if(p->loaderLayerInterfaceVersion<2)return VK_ERROR_INITIALIZATION_FAILED;
 p->loaderLayerInterfaceVersion=2;
 p->pfnGetInstanceProcAddr=instanceAddr;p->pfnGetDeviceProcAddr=deviceAddr;p->pfnGetPhysicalDeviceProcAddr=0;
 return VK_SUCCESS;
}



