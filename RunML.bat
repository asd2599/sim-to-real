@echo off
cd /d D:\Unity\MLTest
call .venv\Scripts\activate
mlagents-learn --run-id=RC_Car_Train_04 --force
pause